using System.Security.Claims;
using MarcelaPaz.Domain.Entidades;
using MarcelaPaz.Domain.Identificacion;
using MarcelaPaz.Infrastructure.Persistence;
using MarcelaPaz.Web.Models;
using MarcelaPaz.Web.Seguridad;
using MarcelaPaz.Web.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MarcelaPaz.Web.Controllers;

/// <summary>
/// Panel de trabajo del TENS: lista de estudiantes y ficha de atención.
/// Muestra sólo lo necesario para atender (identidad, curso, salud vigente
/// y a quién llamar en emergencia): no es la ficha del estudiante, que
/// sigue en <c>Alumnos/Detalle</c> para los demás roles.
/// </summary>
[Authorize(Policy = AccesoSecciones.Enfermeria)]
public class TensController : Controller
{
    private readonly MatriculaDbContext _db;
    private readonly AnioEscolar _anios;
    private readonly EscrituraAuditada _escritura;
    private readonly IAuditoriaAcceso _auditoria;
    private readonly IConfiguration _configuracion;

    public TensController(
        MatriculaDbContext db,
        AnioEscolar anios,
        EscrituraAuditada escritura,
        IAuditoriaAcceso auditoria,
        IConfiguration configuracion)
    {
        _db = db;
        _anios = anios;
        _escritura = escritura;
        _auditoria = auditoria;
        _configuracion = configuracion;
    }

    /// <summary>Severidad para ordenar por señales: alergia, salud/medicación, resto.</summary>
    private static int RangoSenal(TensPanel.EstudianteItem e) =>
        e.TieneAlergia ? 0 : (e.TieneSituacionMedica || e.ConPrescripcionVigente ? 1 : 2);

    private int? FuncionarioActualId =>
        int.TryParse(User.FindFirstValue("funcionario_id"), out var id) ? id : null;

    private bool MedicacionHabilitada =>
        _configuracion.GetValue("Medicacion:Habilitada", false);

    private IQueryable<AtencionTens> AtencionesVigentes =>
        _db.AtencionesTens.AsNoTracking()
            .Where(a => !_db.AtencionesTens.Any(correccion => correccion.CorrigeId == a.Id));

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? curso, string? alerta, string? orden, int pagina = 1)
    {
        var anioConsulta = await _anios.ResolverAsync(null);

        if (anioConsulta is null)
        {
            TempData["Aviso"] =
                "No hay un año escolar con matrícula activa. Secretaría o Dirección debe definirlo en Configuración → Año escolar.";

            return View(new TensPanel());
        }

        // Una sola consulta: estudiantes del año con sus marcas de triage
        // resueltas con EXISTS en la base (antes eran cinco viajes separados).
        var delAnio = await (
                from m in _db.Matriculas.AsNoTracking()
                join e in _db.Estudiantes.AsNoTracking() on m.EstudianteId equals e.Id
                where m.Anio == anioConsulta && m.Estado != "ANULADA"
                select new
                {
                    EstudianteId = e.Id,
                    e.Nombres,
                    e.ApellidoPaterno,
                    e.ApellidoMaterno,
                    Curso = m.Curso != null ? m.Curso.Nombre : null,
                    ConPrescripcionVigente = _db.Prescripciones
                        .Any(p => p.EstudianteId == e.Id && p.Estado == "VIGENTE"),
                    TieneAlergia = _db.SituacionesMedicas
                        .Any(s => s.EstudianteId == e.Id && s.VigenteHasta == null && s.Tipo == "ALERGIA"),
                    TieneSituacionMedica = _db.SituacionesMedicas
                            .Any(s => s.EstudianteId == e.Id && s.VigenteHasta == null)
                        || _db.AntecedentesSalud
                            .Any(a => a.EstudianteId == e.Id && a.TieneSituacionMedica == true),
                })
            .ToListAsync();

        // Un estudiante puede tener más de una matrícula no anulada: se usa la primera.
        var porEstudiante = delAnio
            .GroupBy(m => m.EstudianteId)
            .ToDictionary(g => g.Key, g => g.First());

        var ids = porEstudiante.Keys.ToList();

        // Inicio del día de hoy en Chile (la base guarda UTC), no el del servidor.
        var inicioHoy = HoraChile.InicioDeHoyUtc;

        var hoy = ids.Count == 0
            ? new Dictionary<int, int>()
            : await AtencionesVigentes
                .Where(a => ids.Contains(a.EstudianteId) && a.AtendidoEn >= inicioHoy)
                .GroupBy(a => a.EstudianteId)
                .Select(g => new { EstudianteId = g.Key, Total = g.Count() })
                .ToDictionaryAsync(f => f.EstudianteId, f => f.Total);

        var filas = porEstudiante.Values
            .Select(m => new TensPanel.EstudianteItem
            {
                Id = m.EstudianteId,
                Nombre = string.Join(' ', new[] { m.Nombres, m.ApellidoPaterno, m.ApellidoMaterno }
                    .Where(parte => !string.IsNullOrWhiteSpace(parte))),
                Curso = m.Curso,
                ConPrescripcionVigente = m.ConPrescripcionVigente,
                TieneAlergia = m.TieneAlergia,
                TieneSituacionMedica = m.TieneSituacionMedica,
                AtencionesHoy = hoy.GetValueOrDefault(m.EstudianteId),
            })
            .ToList();

        // Catálogo completo de cursos: se calcula antes de filtrar para que el dropdown no pierda opciones.
        var cursos = filas
            .Where(a => !string.IsNullOrWhiteSpace(a.Curso))
            .Select(a => a.Curso!)
            .Distinct()
            .OrderBy(nombre => nombre, StringComparer.CurrentCulture)
            .ToList();

        // Triage: primero alergias, luego salud/medicación, luego resto.
        filas = filas
            .OrderByDescending(e => e.TieneAlergia)
            .ThenByDescending(e => e.TieneSituacionMedica || e.ConPrescripcionVigente)
            .ThenByDescending(e => e.AtencionesHoy)
            .ThenBy(e => e.Nombre, StringComparer.CurrentCulture)
            .ToList();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var texto = SinTildes(q.Trim()).ToUpperInvariant();

            filas = filas
                .Where(a => SinTildes(a.Nombre).ToUpperInvariant().Contains(texto, StringComparison.Ordinal))
                .ToList();
        }

        if (!string.IsNullOrWhiteSpace(curso))
        {
            filas = filas.Where(a => a.Curso == curso).ToList();
        }

        var filtro = (alerta ?? "todos").Trim().ToLowerInvariant();
        if (filtro is not ("todos" or ""))
        {
            filas = filtro switch
            {
                "alerta" => filas.Where(a => a.TieneAlergia || a.TieneSituacionMedica).ToList(),
                "medicacion" => filas.Where(a => a.ConPrescripcionVigente).ToList(),
                "hoy" => filas.Where(a => a.AtencionesHoy > 0).ToList(),
                _ => filas,
            };
        }
        else
        {
            filtro = "todos";
        }

        var ordenNormalizado = (orden ?? "prioridad").Trim().ToLowerInvariant() switch
        {
            "nombre_asc" or "nombre_desc" or "curso_asc" or "curso_desc"
                or "senales_asc" or "senales_desc"
                or "hoy_asc" or "hoy_desc" => (orden ?? "prioridad").Trim().ToLowerInvariant(),
            _ => "prioridad",
        };

        filas = ordenNormalizado switch
        {
            "nombre_asc" => filas.OrderBy(e => e.Nombre, StringComparer.CurrentCulture).ToList(),
            "nombre_desc" => filas.OrderByDescending(e => e.Nombre, StringComparer.CurrentCulture).ToList(),
            "curso_asc" => filas
                .OrderBy(e => e.Curso is null)
                .ThenBy(e => e.Curso, StringComparer.CurrentCulture)
                .ThenBy(e => e.Nombre, StringComparer.CurrentCulture)
                .ToList(),
            "curso_desc" => filas
                .OrderByDescending(e => e.Curso, StringComparer.CurrentCulture)
                .ThenBy(e => e.Nombre, StringComparer.CurrentCulture)
                .ToList(),
            "senales_asc" => filas
                .OrderBy(RangoSenal)
                .ThenBy(e => e.Nombre, StringComparer.CurrentCulture)
                .ToList(),
            "senales_desc" => filas
                .OrderByDescending(RangoSenal)
                .ThenBy(e => e.Nombre, StringComparer.CurrentCulture)
                .ToList(),
            "hoy_asc" => filas
                .OrderBy(e => e.AtencionesHoy)
                .ThenBy(e => e.Nombre, StringComparer.CurrentCulture)
                .ToList(),
            "hoy_desc" => filas
                .OrderByDescending(e => e.AtencionesHoy)
                .ThenBy(e => e.Nombre, StringComparer.CurrentCulture)
                .ToList(),
            _ => filas,
        };

        await _auditoria.RegistrarAsync("LEER", "MEDICACION", "tens_panel");

        // Paginación: el panel sólo renderiza una página de 50.
        var totalEstudiantes = filas.Count;
        var totalPaginas = Math.Max(1, (int)Math.Ceiling(totalEstudiantes / (double)TensPanel.TamanoPagina));
        var paginaActual = Math.Min(Math.Max(pagina, 1), totalPaginas);

        return View(new TensPanel
        {
            Busqueda = q,
            Curso = string.IsNullOrWhiteSpace(curso) ? null : curso,
            Alerta = filtro,
            Orden = ordenNormalizado,
            Cursos = cursos,
            Estudiantes = filas
                .Skip((paginaActual - 1) * TensPanel.TamanoPagina)
                .Take(TensPanel.TamanoPagina)
                .ToList(),
            TotalEstudiantes = totalEstudiantes,
            Pagina = paginaActual,
        });
    }

    [HttpGet("atender/{id:int}")]
    public async Task<IActionResult> Atender(int id)
    {
        var anioConsulta = await _anios.ResolverAsync(null);

        if (anioConsulta is null)
        {
            TempData["Aviso"] =
                "No hay un año escolar con matrícula activa. Secretaría o Dirección debe definirlo en Configuración → Año escolar.";

            return RedirectToAction(nameof(Index));
        }

        var estudiante = await _db.Estudiantes
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id);

        if (estudiante is null)
        {
            return NotFound();
        }

        var curso = await _db.Matriculas
            .AsNoTracking()
            .Where(m => m.EstudianteId == id && m.Anio == anioConsulta && m.Estado != "ANULADA")
            .Select(m => m.Curso != null ? m.Curso.Nombre : null)
            .FirstOrDefaultAsync();

        var situaciones = await _db.SituacionesMedicas
            .AsNoTracking()
            .Where(s => s.EstudianteId == id && s.VigenteHasta == null)
            .OrderBy(s => s.Id)
            .ToListAsync();

        var antecedente = await _db.AntecedentesSalud
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.EstudianteId == id);

        var contactos = await _db.ContactosEmergencia
            .AsNoTracking()
            .Where(c => c.EstudianteId == id && c.VigenteHasta == null)
            .OrderBy(c => c.Orden)
            .ToListAsync();

        var prescripciones = await _db.Prescripciones
            .AsNoTracking()
            .Where(p => p.EstudianteId == id && p.Estado == "VIGENTE")
            .OrderBy(p => p.VigenteHasta)
            .ToListAsync();

        var atenciones = await AtencionesVigentes
            .Where(a => a.EstudianteId == id)
            .OrderByDescending(a => a.AtendidoEn)
            .ThenByDescending(a => a.Id)
            .Take(20)
            .ToListAsync();

        var idsPrescripcion = prescripciones.Select(p => p.Id).ToList();

        var dosis = idsPrescripcion.Count == 0
            ? new List<AdministracionMedicamento>()
            : await _db.AdministracionesMedicamento
                .AsNoTracking()
                .Where(d => idsPrescripcion.Contains(d.PrescripcionId))
                .OrderByDescending(d => d.AdministradoEn)
                .Take(10)
                .ToListAsync();

        var nombresPrescripcion = prescripciones.ToDictionary(p => p.Id, p => p.Medicamento);

        var idsTens = atenciones.Select(a => a.TensId)
            .Concat(dosis.Select(d => d.TensId))
            .Distinct()
            .ToList();

        var nombresTens = idsTens.Count == 0
            ? new Dictionary<int, string>()
            : await _db.Funcionarios
                .AsNoTracking()
                .Where(f => idsTens.Contains(f.Id))
                .ToDictionaryAsync(f => f.Id, f => f.Nombre);

        var puedeRegistrar = MedicacionHabilitada && User.HasClaim("permiso", "MEDICACION:CREAR");
        var editorId = puedeRegistrar && User.IsInRole("TENS") ? FuncionarioActualId : null;
        var historial = atenciones
            .Select(a => new TensAtencion.HistorialItem
            {
                AtencionEditableId = a.TensId == editorId ? a.Id : null,
                Corregida = a.CorrigeId.HasValue,
                Cuando = a.AtendidoEn,
                Tipo = "ATENCION",
                Motivo = a.Motivo,
                Detalle = a.Tratamiento,
                RegistradoPor = nombresTens.GetValueOrDefault(a.TensId),
            })
            .Concat(dosis.Select(d => new TensAtencion.HistorialItem
            {
                Cuando = d.AdministradoEn,
                Tipo = "DOSIS",
                Motivo = nombresPrescripcion.GetValueOrDefault(d.PrescripcionId, "—"),
                Detalle = string.IsNullOrWhiteSpace(d.Incidencias)
                    ? $"{d.DosisCantidad} {d.DosisUnidad}"
                    : $"{d.DosisCantidad} {d.DosisUnidad} · Incidencias: {d.Incidencias}",
                RegistradoPor = nombresTens.GetValueOrDefault(d.TensId),
            }))
            .OrderByDescending(h => h.Cuando)
            .ToList();

        await _auditoria.RegistrarAsync(
            "LEER", "MEDICACION", "tens_atencion",
            estudianteId: id);

        return View(new TensAtencion
        {
            EstudianteId = estudiante.Id,
            Nombre = estudiante.NombreCompleto,
            Curso = curso,
            Situaciones = situaciones
                .Select(s => string.IsNullOrWhiteSpace(s.Descripcion)
                    ? $"{s.Tipo}{(s.EnTratamiento == true ? " · en tratamiento" : "")}"
                    : $"{s.Tipo}: {s.Descripcion}{(s.EnTratamiento == true ? " · en tratamiento" : "")}")
                .ToList(),
            Alergias = situaciones
                .Where(s => s.Tipo == "ALERGIA")
                .Select(s => string.IsNullOrWhiteSpace(s.Descripcion)
                    ? "Alergia declarada (sin detalle)"
                    : s.Descripcion)
                .ToList(),
            TieneSituacionMedica = antecedente?.TieneSituacionMedica,
            NecesidadesAtencion = antecedente?.NecesidadesAtencion,
            SaleAlBano = antecedente?.SaleAlBano,
            ContactoSanitario = antecedente is null
                ? null
                : string.Join(" · ", new[]
                {
                    antecedente.ContactoSanitarioNombre,
                    antecedente.ContactoSanitarioTelefono,
                }.Where(x => !string.IsNullOrWhiteSpace(x))),
            ContactosEmergencia = contactos
                .Select(c => new TensAtencion.ContactoItem
                {
                    Nombre = c.Nombre,
                    Telefono = c.Telefono,
                    Vinculo = c.Vinculo,
                })
                .ToList(),
            PrescripcionesVigentes = prescripciones
                .Select(p => new TensAtencion.PrescripcionItem
                {
                    Id = p.Id,
                    Medicamento = p.Medicamento,
                    Dosis = $"{p.DosisCantidad} {p.DosisUnidad}",
                    Frecuencia = p.Frecuencia,
                    Horario = p.Horario,
                })
                .ToList(),
            Historial = historial,
            PuedeRegistrar = puedeRegistrar,
        });
    }

    /// <summary>
    /// Registra una atención del libro TENS: fecha, motivo y tratamiento.
    /// Solo TENS activo (el trigger de la base lo valida).
    /// </summary>
    [HttpPost("atencion/{id:int}")]
    [Authorize(Policy = PermisoPolicyProvider.Prefijo + "MEDICACION:CREAR")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegistrarAtencion(
        int id, string? atendidoEn, string? motivo, string? tratamiento)
    {
        if (!MedicacionHabilitada)
        {
            TempData["Aviso"] = "El registro de atenciones está deshabilitado: falta la aprobación del protocolo TENS (MAT-05).";
            return RedirectToAction(nameof(Atender), new { id });
        }

        if (FuncionarioActualId is not int funcionarioId)
        {
            TempData["Aviso"] = "Inicie sesión como funcionario TENS para registrar la atención.";
            return RedirectToAction(nameof(Atender), new { id });
        }

        motivo = motivo?.Trim();
        tratamiento = tratamiento?.Trim();

        if (string.IsNullOrWhiteSpace(motivo) || string.IsNullOrWhiteSpace(tratamiento))
        {
            TempData["Aviso"] = "Indique el motivo y el tratamiento aplicado.";
            return RedirectToAction(nameof(Atender), new { id });
        }

        // La fecha del formulario es hora de Chile, aunque el servidor esté en UTC.
        var cuando = HoraChile.Interpretar(atendidoEn);

        var atencion = new AtencionTens
        {
            EstudianteId = id,
            AtendidoEn = cuando,
            Motivo = motivo.Length > 2000 ? motivo[..2000] : motivo,
            Tratamiento = tratamiento.Length > 2000 ? tratamiento[..2000] : tratamiento,
            TensId = funcionarioId,
        };

        try
        {
            await _escritura.EjecutarAsync(funcionarioId, ct =>
            {
                _db.AtencionesTens.Add(atencion);
                return Task.CompletedTask;
            }, HttpContext.RequestAborted);
        }
        catch (Exception ex) when (ex.InnerException?.Message.Contains("Solo un funcionario con rol TENS") == true
            || ex.Message.Contains("Solo un funcionario con rol TENS"))
        {
            TempData["Aviso"] = "Solo un funcionario con rol TENS activo puede registrar atenciones.";
            return RedirectToAction(nameof(Atender), new { id });
        }
        catch (Exception)
        {
            TempData["Aviso"] = "No se pudo registrar la atención. Intente nuevamente.";
            return RedirectToAction(nameof(Atender), new { id });
        }

        await _auditoria.RegistrarAsync(
            "CREAR", "MEDICACION", "atencion_tens",
            detalle: "{\"evento\":\"registrar_atencion\"}",
            estudianteId: id,
            recursoId: atencion.Id);

        TempData["Notificacion"] = "Atención registrada en el libro TENS.";
        return RedirectToAction(nameof(Atender), new { id });
    }

    [HttpPost("atencion/{id:int}/corregir")]
    [Authorize(Policy = PermisoPolicyProvider.Prefijo + "MEDICACION:CREAR", Roles = "TENS")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CorregirAtencion(
        int id, int atencionId, string? motivo, string? tratamiento, CancellationToken ct)
    {
        if (!MedicacionHabilitada || FuncionarioActualId is not int funcionarioId)
        {
            return Forbid();
        }

        var atencion = await _db.AtencionesTens.AsNoTracking()
            .SingleOrDefaultAsync(a => a.Id == atencionId && a.EstudianteId == id && a.TensId == funcionarioId, ct);
        if (atencion is null)
        {
            return NotFound();
        }

        motivo = motivo?.Trim();
        tratamiento = tratamiento?.Trim();
        if (string.IsNullOrEmpty(motivo) || string.IsNullOrEmpty(tratamiento)
            || motivo.Length > 2000 || tratamiento.Length > 2000)
        {
            TempData["Aviso"] = "Indique el motivo y el tratamiento aplicado, con hasta 2000 caracteres por campo.";
            return RedirectToAction(nameof(Atender), new { id });
        }

        if (atencion.Motivo == motivo && atencion.Tratamiento == tratamiento)
        {
            return RedirectToAction(nameof(Atender), new { id });
        }

        var correccion = new AtencionTens
        {
            CorrigeId = atencion.Id,
            EstudianteId = id,
            AtendidoEn = atencion.AtendidoEn,
            Motivo = motivo,
            Tratamiento = tratamiento,
            TensId = funcionarioId,
        };

        try
        {
            await _escritura.EjecutarAsync(funcionarioId, _ =>
            {
                _db.AtencionesTens.Add(correccion);
                return Task.CompletedTask;
            }, ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ux_atencion_tens_corrige" })
        {
            TempData["Aviso"] = "La atención ya fue corregida. Abra la versión actual antes de editar.";
            return RedirectToAction(nameof(Atender), new { id });
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.InsufficientPrivilege })
        {
            return Forbid();
        }

        TempData["Notificacion"] = "Cambios guardados en el historial de enfermería.";
        return RedirectToAction(nameof(Atender), new { id });
    }

    /// <summary>
    /// Registra una dosis administrada por un TENS. Misma regla que
    /// <c>AlumnosController.RegistrarDosis</c>: orden VIGENTE validada y
    /// autorización otorgada; el trigger de la base lo valida.
    /// </summary>
    [HttpPost("dosis/{id:int}")]
    [Authorize(Policy = PermisoPolicyProvider.Prefijo + "MEDICACION:CREAR")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegistrarDosis(
        int id, int prescripcionId, string? administradoEn, string? incidencias)
    {
        if (!MedicacionHabilitada)
        {
            TempData["Aviso"] = "El registro de medicación está deshabilitado: falta la aprobación del protocolo TENS (MAT-05).";
            return RedirectToAction(nameof(Atender), new { id });
        }

        if (FuncionarioActualId is not int funcionarioId)
        {
            TempData["Aviso"] = "Inicie sesión como funcionario TENS para registrar la dosis.";
            return RedirectToAction(nameof(Atender), new { id });
        }

        // La fecha del formulario es hora de Chile, aunque el servidor esté en UTC.
        var cuando = HoraChile.Interpretar(administradoEn);

        try
        {
            string? error = null;
            await _escritura.EjecutarAsync(funcionarioId, async ct =>
            {
                var prescripcion = await _db.Prescripciones
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.Id == prescripcionId && p.EstudianteId == id, ct);

                if (prescripcion is null)
                {
                    error = "La prescripción no corresponde al estudiante.";
                    return;
                }

                _db.AdministracionesMedicamento.Add(new AdministracionMedicamento
                {
                    PrescripcionId = prescripcionId,
                    AdministradoEn = cuando,
                    DosisCantidad = prescripcion.DosisCantidad,
                    DosisUnidad = prescripcion.DosisUnidad,
                    TensId = funcionarioId,
                    Incidencias = string.IsNullOrWhiteSpace(incidencias) ? null : incidencias.Trim(),
                });
                await _db.SaveChangesAsync(ct);
            }, HttpContext.RequestAborted);

            if (error is not null)
            {
                TempData["Aviso"] = error;
            }
            else
            {
                await _auditoria.RegistrarAsync("CREAR", "MEDICACION", "administracion_medicamento",
                    detalle: "{\"evento\":\"registrar_dosis\"}", estudianteId: id, recursoId: prescripcionId);
                TempData["Notificacion"] = "Dosis registrada por TENS.";
            }
        }
        catch (Exception ex) when (ex.InnerException?.Message.Contains("Solo un funcionario con rol TENS") == true
            || ex.Message.Contains("Solo un funcionario con rol TENS"))
        {
            TempData["Aviso"] = "Solo un funcionario con rol TENS activo puede registrar dosis.";
        }
        catch (DbUpdateException)
        {
            TempData["Aviso"] = "No se pudo registrar: revise orden vigente, validada y autorización otorgada.";
        }

        return RedirectToAction(nameof(Atender), new { id });
    }

    private static string SinTildes(string texto) =>
        new string(texto
            .Normalize(System.Text.NormalizationForm.FormD)
            .Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c)
                != System.Globalization.UnicodeCategory.NonSpacingMark)
            .ToArray());
}
