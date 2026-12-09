using System.Globalization;
using System.Security.Claims;
using MarcelaPaz.Domain.Entidades;
using MarcelaPaz.Domain.Identificacion;
using MarcelaPaz.Infrastructure.Documentos;
using MarcelaPaz.Infrastructure.Persistence;
using MarcelaPaz.Web.Seguridad;
using MarcelaPaz.Web.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MarcelaPaz.Web.Controllers;

/// <summary>
/// Constancia de egreso de 8º básico: el documento que reemplaza al
/// certificado de alumno regular para quien ya terminó el último nivel del
/// colegio.
///
/// Sólo se emite con un egreso vigente. El texto y la firma oficiales los
/// define Dirección y viven en la configuración; mientras falten, el documento
/// sale marcado como provisional y la emisión lo deja registrado.
/// </summary>
public class ConstanciasController : Controller
{
    private static readonly CultureInfo EspanolChile = new("es-CL");

    private readonly MatriculaDbContext _db;
    private readonly ConstanciaEgresoPdf _pdf;
    private readonly EscrituraAuditada _escritura;
    private readonly IAuditoriaAcceso _auditoria;
    private readonly DatosInstitucion _institucion;
    private readonly ConstanciaEgresoOpciones _opciones;
    private readonly IWebHostEnvironment _entorno;

    public ConstanciasController(
        MatriculaDbContext db,
        ConstanciaEgresoPdf pdf,
        EscrituraAuditada escritura,
        IAuditoriaAcceso auditoria,
        IOptions<DatosInstitucion> institucion,
        IOptions<ConstanciaEgresoOpciones> opciones,
        IWebHostEnvironment entorno)
    {
        _db = db;
        _pdf = pdf;
        _escritura = escritura;
        _auditoria = auditoria;
        _institucion = institucion.Value;
        _opciones = opciones.Value;
        _entorno = entorno;
    }

    /// <summary>
    /// Emite la constancia del alumno y devuelve el PDF. Es POST porque crea un
    /// folio y un registro. Sin egreso vigente no hay constancia: el certificado
    /// de alumno regular y la constancia cubren situaciones distintas.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = PermisoPolicyProvider.Prefijo + "GENERAL:LEER")]
    public async Task<IActionResult> Emitir(int id)
    {
        // La emite quien maneja el egreso (área EGRESO, paso 34).
        if (!User.HasClaim("permiso", "EGRESO:CREAR"))
        {
            return Forbid();
        }

        var estudiante = await _db.Estudiantes
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id);

        if (estudiante is null)
        {
            return NotFound();
        }

        var egreso = await _db.EgresosEstudiante
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.EstudianteId == id && e.AnuladoEn == null);

        if (egreso is null)
        {
            TempData["Aviso"] =
                "El alumno no tiene un egreso vigente: no se puede emitir la constancia de egreso.";
            return RedirectToAction("Detalle", "Alumnos", new { id });
        }

        var funcionarioId = int.TryParse(User.FindFirstValue("funcionario_id"), out var fid)
            ? fid
            : (int?)null;

        if (funcionarioId is null)
        {
            TempData["Aviso"] = "Inicie sesión como funcionario para emitir la constancia.";
            return RedirectToAction("Detalle", "Alumnos", new { id });
        }

        // Curso con que terminó 8º: sale del mismo año del egreso.
        var matricula = await _db.Matriculas
            .AsNoTracking()
            .Include(m => m.Curso)
            .FirstOrDefaultAsync(m =>
                m.EstudianteId == id
                && m.Anio == egreso.Anio
                && m.Estado != "ANULADA");

        var pendiente = _opciones.EstaPendiente;
        var cargo = CargoFirma();

        var nombreFirmante = !string.IsNullOrWhiteSpace(_opciones.FirmanteNombreOficial)
            ? _opciones.FirmanteNombreOficial.Trim()
            : await _db.Funcionarios
                .AsNoTracking()
                .Where(f => f.Activo
                    && f.Roles.Any(r => r.Hasta == null && r.Rol != null && r.Rol.Codigo == "DIRECCION"))
                .OrderBy(f => f.Id)
                .Select(f => f.Nombre)
                .FirstOrDefaultAsync();

        if (string.IsNullOrWhiteSpace(nombreFirmante))
        {
            nombreFirmante = string.IsNullOrWhiteSpace(_institucion.FirmanteNombre)
                ? "La Dirección"
                : _institucion.FirmanteNombre.Trim();
        }

        var constancia = new ConstanciaEgreso
        {
            Folio = $"CEG-{egreso.Anio}-TMP-{Guid.NewGuid():N}",
            EgresoId = egreso.Id,
            EstudianteId = id,
            Anio = egreso.Anio,
            EmitidoPor = funcionarioId,
            EmitidoEn = DateTimeOffset.UtcNow,
            FirmanteNombre = nombreFirmante,
            FirmanteCargo = cargo,
            Provisional = pendiente,
        };

        await _escritura.EjecutarAsync(funcionarioId.Value, async ct =>
        {
            _db.ConstanciasEgreso.Add(constancia);
            await _db.SaveChangesAsync(ct);
            constancia.Folio = EmisionConstancia.FormatoFolio(egreso.Anio, constancia.Id);
        }, HttpContext.RequestAborted);

        await _auditoria.RegistrarAsync(
            "EMITIR",
            "EGRESO",
            "constancia_egreso",
            detalle: $"{{\"evento\":\"emitir_constancia\",\"folio\":\"{constancia.Folio}\",\"provisional\":{pendiente.ToString().ToLowerInvariant()}}}",
            estudianteId: id,
            recursoId: constancia.Id);

        var documento = Armar(estudiante, egreso.Anio, matricula?.Curso?.Nombre, constancia.Folio, pendiente, cargo);

        return File(_pdf.Generar(documento).Generar(), "application/pdf", $"constancia-egreso-{constancia.Folio}.pdf");
    }

    /// <summary>
    /// Vuelve a generar una constancia ya emitida, con su folio. Sólo sirve
    /// mientras el egreso siga vigente: si se anuló, el documento deja de
    /// entregarse.
    /// </summary>
    [HttpGet]
    [Authorize(Policy = PermisoPolicyProvider.Prefijo + "GENERAL:LEER")]
    public async Task<IActionResult> Descargar(int id)
    {
        if (!User.HasClaim("permiso", "EGRESO:LEER") && !User.HasClaim("permiso", "EGRESO:CREAR"))
        {
            return Forbid();
        }

        var constancia = await _db.ConstanciasEgreso
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id && c.AnuladoEn == null);

        if (constancia is null)
        {
            return NotFound();
        }

        var estudiante = await _db.Estudiantes
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == constancia.EstudianteId);

        if (estudiante is null)
        {
            return NotFound();
        }

        // Sin egreso vigente no hay constancia válida, aunque la fila exista.
        var vigente = await _db.EgresosEstudiante
            .AsNoTracking()
            .AnyAsync(e => e.Id == constancia.EgresoId && e.AnuladoEn == null);

        if (!vigente)
        {
            TempData["Aviso"] = "La constancia no se puede descargar: su egreso fue anulado.";
            return RedirectToAction("Detalle", "Alumnos", new { id = constancia.EstudianteId });
        }

        var matricula = await _db.Matriculas
            .AsNoTracking()
            .Include(m => m.Curso)
            .FirstOrDefaultAsync(m =>
                m.EstudianteId == constancia.EstudianteId
                && m.Anio == constancia.Anio
                && m.Estado != "ANULADA");

        await _auditoria.RegistrarAsync(
            "DESCARGAR",
            "EGRESO",
            "constancia_egreso",
            detalle: $"{{\"evento\":\"descargar_constancia\",\"folio\":\"{constancia.Folio}\"}}",
            estudianteId: constancia.EstudianteId,
            recursoId: constancia.Id);

        var documento = Armar(
            estudiante,
            constancia.Anio,
            matricula?.Curso?.Nombre,
            constancia.Folio,
            constancia.Provisional,
            string.IsNullOrWhiteSpace(constancia.FirmanteCargo) ? CargoFirma() : constancia.FirmanteCargo.Trim());

        return File(_pdf.Generar(documento).Generar(), "application/pdf", $"constancia-egreso-{constancia.Folio}.pdf");
    }

    /// <summary>Cargo impreso bajo la firma: el oficial si Dirección ya lo definió.</summary>
    private string CargoFirma() =>
        !string.IsNullOrWhiteSpace(_opciones.FirmanteCargoOficial)
            ? _opciones.FirmanteCargoOficial.Trim()
            : !string.IsNullOrWhiteSpace(_institucion.FirmanteCargo)
                ? _institucion.FirmanteCargo.Trim()
                : "Dirección";

    /// <summary>
    /// Arma el contenido del documento con los datos del expediente. El texto
    /// oficial sólo se imprime si Dirección ya lo aprobó.
    /// </summary>
    private DocumentoConstanciaEgreso Armar(
        Estudiante estudiante,
        int anio,
        string? curso,
        string folio,
        bool provisional,
        string cargo)
    {
        var hoy = HoraChile.AHoraLocal(DateTimeOffset.UtcNow).Date;

        return new DocumentoConstanciaEgreso
        {
            Sostenedor = _institucion.Sostenedor,
            Establecimiento = _institucion.Establecimiento,
            Rbd = _institucion.Rbd,
            Reconocimiento = _institucion.LineaReconocimiento,
            Direccion = _institucion.Direccion,
            AlumnoNombre = estudiante.NombreCompleto,
            AlumnoDocumento = string.Equals(estudiante.TipoIdentificador, "RUN", StringComparison.OrdinalIgnoreCase)
                ? $"RUN {RutChileno.Formatear(estudiante.Identificador)}"
                : $"{estudiante.TipoIdentificador.Trim().ToUpperInvariant()} {estudiante.Identificador.Trim().ToUpperInvariant()}",
            Curso = curso,
            Anio = anio,
            LugarFecha = $"{_institucion.LugarEmision}, {hoy.ToString("d 'de' MMMM 'de' yyyy", EspanolChile)}",
            TextoOficial = provisional ? null : _opciones.TextoOficial.Trim(),
            Provisional = provisional,
            FirmanteCargo = cargo,
            Folio = folio,
            Logo = LogoInstitucional(),
        };
    }

    /// <summary>
    /// Lee el escudo desde wwwroot (el mismo PNG con lema de la ficha);
    /// si falta, la constancia se genera sin logo.
    /// </summary>
    private byte[]? LogoInstitucional()
    {
        var ruta = Path.Combine(_entorno.WebRootPath, "images", "logo-mpaz-con-lema.png");

        return System.IO.File.Exists(ruta) ? System.IO.File.ReadAllBytes(ruta) : null;
    }
}
