using System.Globalization;
using System.Security.Claims;
using MarcelaPaz.Domain.Entidades;
using MarcelaPaz.Infrastructure.Persistence;
using MarcelaPaz.Web.Models;
using MarcelaPaz.Web.Seguridad;
using MarcelaPaz.Web.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MarcelaPaz.Web.Controllers;

/// <summary>
/// Órdenes médicas (MAT-05). El TENS carga la orden que llega del médico y
/// Dirección la valida con <c>MEDICACION:VALIDAR</c>; hasta esa validación la
/// dosis queda bloqueada por el disparador de la base. Quien carga la orden no
/// puede validarla.
/// </summary>
[Authorize]
[Route("ordenes-medicas")]
public class PrescripcionesController : Controller
{
    private readonly MatriculaDbContext _db;
    private readonly AnioEscolar _anios;
    private readonly EscrituraAuditada _escritura;
    private readonly IAuditoriaAcceso _auditoria;
    private readonly ExpedienteDocumentos _documentos;
    private readonly IConfiguration _configuracion;

    public PrescripcionesController(
        MatriculaDbContext db,
        AnioEscolar anios,
        EscrituraAuditada escritura,
        IAuditoriaAcceso auditoria,
        ExpedienteDocumentos documentos,
        IConfiguration configuracion)
    {
        _db = db;
        _anios = anios;
        _escritura = escritura;
        _auditoria = auditoria;
        _documentos = documentos;
        _configuracion = configuracion;
    }

    private int? FuncionarioActualId =>
        int.TryParse(User.FindFirstValue("funcionario_id"), out var id) ? id : null;

    private bool MedicacionHabilitada =>
        _configuracion.GetValue("Medicacion:Habilitada", false);

    private static DateOnly Hoy =>
        DateOnly.FromDateTime(HoraChile.AHoraLocal(DateTimeOffset.UtcNow).DateTime);

    [HttpGet("")]
    [Authorize(Policy = PermisoPolicyProvider.Prefijo + "MEDICACION:LEER")]
    public async Task<IActionResult> Index(string? estado)
    {
        var filtro = (estado ?? "todas").Trim().ToLowerInvariant();

        if (filtro is not ("todas" or "pendientes" or "vigentes"))
        {
            filtro = "todas";
        }

        var consulta = _db.Prescripciones.AsNoTracking();

        if (filtro == "pendientes")
        {
            consulta = consulta.Where(p => p.Estado == "PENDIENTE_VALIDACION");
        }
        else if (filtro == "vigentes")
        {
            consulta = consulta.Where(p => p.Estado == "VIGENTE");
        }

        var crudas = await (
                from p in consulta
                join e in _db.Estudiantes.AsNoTracking() on p.EstudianteId equals e.Id
                select new
                {
                    Prescripcion = p,
                    e.Nombres,
                    e.ApellidoPaterno,
                    e.ApellidoMaterno,
                })
            .ToListAsync();

        var ids = crudas.Select(c => c.Prescripcion.EstudianteId).Distinct().ToList();
        var anio = await _anios.ResolverAsync(null);

        var cursos = anio is null || ids.Count == 0
            ? new Dictionary<int, string?>()
            : (await _db.Matriculas.AsNoTracking()
                    .Where(m => m.Anio == anio && ids.Contains(m.EstudianteId) && m.Estado != "ANULADA")
                    .Select(m => new { m.EstudianteId, Curso = m.Curso != null ? m.Curso.Nombre : null })
                    .ToListAsync())
                .GroupBy(x => x.EstudianteId)
                .ToDictionary(g => g.Key, g => g.First().Curso);

        var funcionarios = crudas
            .SelectMany(c => new[] { c.Prescripcion.TensResponsableId, c.Prescripcion.ValidadaPor })
            .Where(f => f.HasValue)
            .Select(f => f!.Value)
            .Distinct()
            .ToList();

        var nombres = funcionarios.Count == 0
            ? new Dictionary<int, string>()
            : await _db.Funcionarios.AsNoTracking()
                .Where(f => funcionarios.Contains(f.Id))
                .ToDictionaryAsync(f => f.Id, f => f.Nombre);

        var hoy = Hoy;

        var filas = crudas
            .Select(c => new OrdenMedicaFila
            {
                Id = c.Prescripcion.Id,
                EstudianteId = c.Prescripcion.EstudianteId,
                Estudiante = string.Join(' ', new[] { c.Nombres, c.ApellidoPaterno, c.ApellidoMaterno }
                    .Where(parte => !string.IsNullOrWhiteSpace(parte))),
                Curso = cursos.GetValueOrDefault(c.Prescripcion.EstudianteId),
                Medicamento = c.Prescripcion.Medicamento,
                Dosis = $"{c.Prescripcion.DosisCantidad.ToString("0.##", CultureInfo.CurrentCulture)} {c.Prescripcion.DosisUnidad}",
                Frecuencia = c.Prescripcion.Frecuencia,
                Horario = c.Prescripcion.Horario,
                VigenteDesde = c.Prescripcion.VigenteDesde,
                VigenteHasta = c.Prescripcion.VigenteHasta,
                Estado = c.Prescripcion.Estado,
                Medico = c.Prescripcion.MedicoNombre,
                CargadaPor = c.Prescripcion.TensResponsableId is int carga
                    ? nombres.GetValueOrDefault(carga)
                    : null,
                ValidadaPor = c.Prescripcion.ValidadaPor is int valida
                    ? nombres.GetValueOrDefault(valida)
                    : null,
                DocumentoId = c.Prescripcion.OrdenDocumentoId,
                Vencida = c.Prescripcion.VigenteHasta < hoy,
            })
            .OrderByDescending(f => f.Estado == "PENDIENTE_VALIDACION")
            .ThenBy(f => f.Estado != "VIGENTE")
            .ThenByDescending(f => f.VigenteHasta)
            .ToList();

        await _auditoria.RegistrarAsync("LEER", "MEDICACION", "ordenes_medicas");

        return View(new OrdenesMedicasPagina
        {
            Ordenes = filas,
            Estado = filtro,
            Pendientes = await _db.Prescripciones
                .CountAsync(p => p.Estado == "PENDIENTE_VALIDACION"),
            PuedeValidar = User.HasClaim("permiso", "MEDICACION:VALIDAR"),
        });
    }

    [HttpGet("cargar/{estudianteId:int}")]
    [Authorize(Policy = PermisoPolicyProvider.Prefijo + "MEDICACION:CREAR")]
    public async Task<IActionResult> Cargar(int estudianteId)
    {
        var modelo = await CargarContextoAsync(estudianteId, null);
        return modelo is null ? NotFound() : View(modelo);
    }

    [HttpPost("cargar/{estudianteId:int}")]
    [Authorize(Policy = PermisoPolicyProvider.Prefijo + "MEDICACION:CREAR")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(16 * 1024 * 1024)]
    public async Task<IActionResult> Cargar(int estudianteId, NuevaOrdenMedica formulario, IFormFile? orden)
    {
        if (!MedicacionHabilitada)
        {
            TempData["Aviso"] = "El registro de medicación está deshabilitado en la configuración del portal.";
            return RedirectToAction(nameof(Cargar), new { estudianteId });
        }

        if (FuncionarioActualId is not int funcionarioId)
        {
            return Forbid();
        }

        var modelo = await CargarContextoAsync(estudianteId, formulario);

        if (modelo is null)
        {
            return NotFound();
        }

        var error = await ValidarFormularioAsync(estudianteId, formulario, orden);

        if (error is not null)
        {
            modelo.Error = error;
            return View(modelo);
        }

        var desde = Fecha(formulario.VigenteDesde)!.Value;
        var hasta = Fecha(formulario.VigenteHasta)!.Value;

        ResultadoArchivo? guardado = null;
        var ordenId = 0;

        try
        {
            await _escritura.EjecutarAsync(funcionarioId, async ct =>
            {
                int? documentoId = null;

                // El escaneo es opcional (paso 45): si viene, se guarda como
                // documento sensible antes de la orden.
                if (orden is not null && orden.Length > 0)
                {
                    guardado = await _documentos.GuardarAsync(orden, estudianteId, ct);

                    var documento = new Documento
                    {
                        EstudianteId = estudianteId,
                        Tipo = "ORDEN_MEDICA",
                        Sensibilidad = "SALUD",
                        NombreOriginal = guardado.Nombre,
                        MimeType = guardado.Mime,
                        TamanoBytes = guardado.Tamano,
                        RutaAlmacenamiento = guardado.Ruta,
                        HashSha256 = guardado.Hash,
                        SubidoPor = funcionarioId,
                        SubidoEn = DateTimeOffset.UtcNow,
                    };

                    _db.Documentos.Add(documento);
                    await _db.SaveChangesAsync(ct);
                    documentoId = documento.Id;
                }

                var prescripcion = new Prescripcion
                {
                    EstudianteId = estudianteId,
                    AutorizacionId = formulario.AutorizacionId,
                    TipoAutorizacion = "MEDICACION",
                    Medicamento = formulario.Medicamento!.Trim(),
                    DosisCantidad = formulario.DosisCantidad!.Value,
                    DosisUnidad = formulario.DosisUnidad!.Trim(),
                    Via = formulario.Via!.Trim(),
                    Frecuencia = formulario.Frecuencia!.Trim(),
                    Horario = Vacio(formulario.Horario),
                    Precauciones = Vacio(formulario.Precauciones),
                    MedicoNombre = Vacio(formulario.MedicoNombre),
                    OrdenDocumentoId = documentoId,
                    VigenteDesde = desde,
                    VigenteHasta = hasta,
                    Estado = "PENDIENTE_VALIDACION",
                    TensResponsableId = funcionarioId,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow,
                };

                _db.Prescripciones.Add(prescripcion);
                await _db.SaveChangesAsync(ct);
                ordenId = prescripcion.Id;
            }, HttpContext.RequestAborted);
        }
        catch (ArchivoInvalidoException ex)
        {
            if (guardado is not null)
            {
                _documentos.Eliminar(guardado.Ruta);
            }

            modelo.Error = ex.Message;
            return View(modelo);
        }
        catch (Exception ex) when (ex is DbUpdateException or IOException or UnauthorizedAccessException)
        {
            if (guardado is not null)
            {
                _documentos.Eliminar(guardado.Ruta);
            }

            modelo.Error = "No se pudo guardar la orden médica. Revise los datos e intente nuevamente.";
            return View(modelo);
        }

        await _auditoria.RegistrarAsync(
            "CREAR", "MEDICACION", "prescripcion",
            detalle: "{\"evento\":\"cargar_orden\"}",
            estudianteId: estudianteId,
            recursoId: ordenId);

        TempData["Notificacion"] = "Orden médica cargada. Queda pendiente de validación por Dirección.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id:int}/validar")]
    [Authorize(Policy = PermisoPolicyProvider.Prefijo + "MEDICACION:VALIDAR")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Validar(int id)
    {
        if (!MedicacionHabilitada)
        {
            TempData["Aviso"] = "El registro de medicación está deshabilitado en la configuración del portal.";
            return RedirectToAction(nameof(Index));
        }

        if (FuncionarioActualId is not int funcionarioId)
        {
            return Forbid();
        }

        var prescripcion = await _db.Prescripciones.FirstOrDefaultAsync(p => p.Id == id);

        if (prescripcion is null)
        {
            return NotFound();
        }

        if (prescripcion.Estado != "PENDIENTE_VALIDACION")
        {
            TempData["Aviso"] = "La orden ya fue revisada; no está pendiente de validación.";
            return RedirectToAction(nameof(Index));
        }

        if (!PuedeValidar(prescripcion.TensResponsableId, funcionarioId))
        {
            TempData["Aviso"] = "Quien cargó la orden no puede validarla. Pida la revisión a otra persona.";
            return RedirectToAction(nameof(Index));
        }

        if (prescripcion.VigenteHasta < Hoy)
        {
            TempData["Aviso"] = "La orden ya venció según sus fechas: no se puede validar.";
            return RedirectToAction(nameof(Index));
        }

        var autorizacion = await _db.Autorizaciones.AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == prescripcion.AutorizacionId);

        if (autorizacion is null || autorizacion.Estado != "OTORGADA" || autorizacion.RevocadaEn is not null)
        {
            TempData["Aviso"] = "La autorización del apoderado no está otorgada: no se puede validar la orden.";
            return RedirectToAction(nameof(Index));
        }

        var hoy = Hoy;

        if ((autorizacion.VigenteDesde is DateOnly autorizaDesde && hoy < autorizaDesde)
            || (autorizacion.VigenteHasta is DateOnly autorizaHasta && hoy > autorizaHasta))
        {
            TempData["Aviso"] = "La autorización del apoderado está fuera de su vigencia: pida una nueva firma.";
            return RedirectToAction(nameof(Index));
        }

        prescripcion.Estado = "VIGENTE";
        prescripcion.ValidadaPor = funcionarioId;
        prescripcion.ValidadaEn = DateTimeOffset.UtcNow;

        try
        {
            await _escritura.EjecutarAsync(funcionarioId, _ => Task.CompletedTask, HttpContext.RequestAborted);
        }
        catch (DbUpdateException)
        {
            TempData["Aviso"] = "No se pudo validar la orden. Intente nuevamente.";
            return RedirectToAction(nameof(Index));
        }

        await _auditoria.RegistrarAsync(
            "EMITIR", "MEDICACION", "prescripcion",
            detalle: "{\"evento\":\"validar_orden\"}",
            estudianteId: prescripcion.EstudianteId,
            recursoId: prescripcion.Id);

        TempData["Notificacion"] = "Orden médica validada. Desde ahora se puede registrar la dosis.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Quien cargó la orden no puede validarla.</summary>
    public static bool PuedeValidar(int? cargadaPor, int validador) =>
        cargadaPor != validador;

    // ── Apoyo ────────────────────────────────────────────────────────────────

    private async Task<OrdenMedicaCargar?> CargarContextoAsync(int estudianteId, NuevaOrdenMedica? formulario)
    {
        var estudiante = await _db.Estudiantes.AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == estudianteId);

        if (estudiante is null)
        {
            return null;
        }

        var anio = await _anios.ResolverAsync(null);

        var curso = anio is null
            ? null
            : await _db.Matriculas.AsNoTracking()
                .Where(m => m.EstudianteId == estudianteId && m.Anio == anio && m.Estado != "ANULADA")
                .Select(m => m.Curso != null ? m.Curso.Nombre : null)
                .FirstOrDefaultAsync();

        var autorizaciones = await (
                from a in _db.Autorizaciones.AsNoTracking()
                where a.EstudianteId == estudianteId
                    && a.Tipo == "MEDICACION"
                    && a.Estado == "OTORGADA"
                    && a.RevocadaEn == null
                    && !_db.Prescripciones.Any(p => p.AutorizacionId == a.Id)
                orderby a.Id descending
                select a)
            .ToListAsync();

        return new OrdenMedicaCargar
        {
            EstudianteId = estudianteId,
            Estudiante = estudiante.NombreCompleto,
            Curso = curso,
            Habilitada = MedicacionHabilitada,
            Autorizaciones = autorizaciones
                .Select(a => new AutorizacionDisponible
                {
                    Id = a.Id,
                    Texto = a.VigenteHasta is DateOnly hasta
                        ? $"Autorización de medicación firmada el {a.FechaFirma:dd-MM-yyyy} (hasta el {hasta:dd-MM-yyyy})"
                        : $"Autorización de medicación firmada el {a.FechaFirma:dd-MM-yyyy}",
                })
                .ToList(),
            Formulario = formulario ?? new NuevaOrdenMedica(),
        };
    }

    private async Task<string?> ValidarFormularioAsync(
        int estudianteId, NuevaOrdenMedica formulario, IFormFile? orden)
    {
        if (formulario.AutorizacionId <= 0)
        {
            return "Elija la autorización de medicación del apoderado.";
        }

        var autorizacion = await _db.Autorizaciones.AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == formulario.AutorizacionId
                && a.EstudianteId == estudianteId
                && a.Tipo == "MEDICACION"
                && a.Estado == "OTORGADA"
                && a.RevocadaEn == null);

        if (autorizacion is null)
        {
            return "La autorización elegida no está otorgada para este estudiante.";
        }

        if (await _db.Prescripciones.AnyAsync(p => p.AutorizacionId == autorizacion.Id))
        {
            return "Esa autorización ya tiene una orden médica cargada.";
        }

        var hoy = Hoy;

        if ((autorizacion.VigenteDesde is DateOnly desdeAutorizacion && hoy < desdeAutorizacion)
            || (autorizacion.VigenteHasta is DateOnly hastaAutorizacion && hoy > hastaAutorizacion))
        {
            return "La autorización del apoderado está fuera de su vigencia: pida una nueva firma.";
        }

        if (string.IsNullOrWhiteSpace(formulario.Medicamento))
        {
            return "Indique el medicamento.";
        }

        if (formulario.DosisCantidad is not decimal dosis || dosis <= 0 || dosis > 99_999.99m)
        {
            return "Indique una dosis mayor que cero.";
        }

        if (string.IsNullOrWhiteSpace(formulario.DosisUnidad)
            || string.IsNullOrWhiteSpace(formulario.Via)
            || string.IsNullOrWhiteSpace(formulario.Frecuencia))
        {
            return "Complete la unidad de la dosis, la vía y la frecuencia.";
        }

        var desde = Fecha(formulario.VigenteDesde);
        var hasta = Fecha(formulario.VigenteHasta);

        if (desde is null || hasta is null)
        {
            return "Indique la fecha de inicio y la fecha de término de la orden.";
        }

        if (hasta < desde)
        {
            return "La fecha de término no puede ser anterior a la de inicio.";
        }

        if (hasta < hoy)
        {
            return "La orden ya venció según sus fechas.";
        }

        if (orden is not null && orden.Length > 0)
        {
            var errorArchivo = ExpedienteDocumentos.Validar(orden);

            if (errorArchivo is not null)
            {
                return errorArchivo;
            }
        }

        return null;
    }

    private static DateOnly? Fecha(string? texto) =>
        DateOnly.TryParseExact(texto?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var fecha)
            ? fecha
            : null;

    private static string? Vacio(string? texto) =>
        string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
}
