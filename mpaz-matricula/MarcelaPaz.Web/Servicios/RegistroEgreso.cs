using MarcelaPaz.Domain.Entidades;
using MarcelaPaz.Domain.Identificacion;
using MarcelaPaz.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MarcelaPaz.Web.Servicios;

/// <summary>
/// Reglas del egreso de 8º básico: alta, corrección y anulación. Trabaja sobre
/// el contexto y no guarda: el controlador envuelve cada cambio en
/// <c>EscrituraAuditada</c>, que guarda y deja la auditoría.
/// </summary>
public sealed class RegistroEgreso
{
    /// <summary>Motivo fijo cuando el estudiante repite 8º básico.</summary>
    public const string MotivoRepeticion = "El estudiante repite 8º básico";

    private const string EstadoAnulada = "ANULADA";

    private readonly MatriculaDbContext _db;

    public RegistroEgreso(MatriculaDbContext db) => _db = db;

    /// <summary>
    /// Resultado de una acción del egreso. <c>Anio</c> es el año del egreso
    /// afectado y <c>Egreso</c> la fila tocada, cuando la hay.
    /// </summary>
    public sealed record Resultado(
        bool Hecho,
        string Mensaje,
        short? Anio = null,
        EgresoEstudiante? Egreso = null)
    {
        public static Resultado Falla(string mensaje) => new(false, mensaje);
    }

    /// <summary>
    /// Registra el egreso del año de la última matrícula no anulada: en ese año
    /// el estudiante terminó 8º básico. Se permite registrar en el mismo año
    /// activo (cuando aprueba); sólo se bloquea si la matrícula es de un año
    /// posterior al activo. Un egreso vigente impide duplicarlo (uno anulado no).
    /// </summary>
    public async Task<Resultado> RegistrarAsync(
        int estudianteId,
        int anioActivo,
        int funcionarioId,
        DateTimeOffset ahora)
    {
        var ultima = await _db.Matriculas
            .AsNoTracking()
            .Include(m => m.Curso)
            .Where(m => m.EstudianteId == estudianteId && m.Estado != EstadoAnulada)
            .OrderByDescending(m => m.Anio)
            .FirstOrDefaultAsync();

        if (ultima is null
            || !NivelesCurso.EsUltimo(NivelesCurso.DesdeNombre(ultima.Curso?.Nombre)))
        {
            return Resultado.Falla(
                "No se registró el egreso: la última matrícula del estudiante no es de 8º básico.");
        }

        // Mientras curse 8º en un año posterior al activo no es egresado: falta
        // que termine el año. En el mismo año activo ya se puede registrar el
        // egreso (cuando aprueba).
        if (ultima.Anio > anioActivo)
        {
            return Resultado.Falla(
                $"No se registró el egreso: la matrícula de 8º básico es del año {ultima.Anio}, posterior al año activo {anioActivo}.");
        }

        // Sólo un egreso vigente impide registrar otro: uno anulado deja volver a
        // registrarlo (así se corrige un egreso mal anulado).
        var existente = await _db.EgresosEstudiante
            .FirstOrDefaultAsync(e => e.EstudianteId == estudianteId && e.AnuladoEn == null);

        if (existente is not null)
        {
            return Resultado.Falla(
                $"El egreso ya estaba registrado (año {existente.Anio}): no se duplicó.");
        }

        var egreso = new EgresoEstudiante
        {
            EstudianteId = estudianteId,
            Anio = ultima.Anio,
            RegistradoEn = ahora,
            RegistradoPor = funcionarioId,
        };

        _db.EgresosEstudiante.Add(egreso);

        return new Resultado(
            true,
            $"Egreso de 8º básico registrado (año {ultima.Anio}). No se abrió un expediente nuevo.",
            ultima.Anio,
            egreso);
    }

    /// <summary>
    /// Corrige el año del egreso vigente, con motivo. No borra el registro: deja
    /// quién lo corrigió y cuándo.
    /// </summary>
    public async Task<Resultado> CorregirAsync(
        int estudianteId,
        short anio,
        string? motivo,
        int anioActivo,
        int funcionarioId,
        DateTimeOffset ahora)
    {
        if (anio < 2000 || anio > anioActivo)
        {
            return Resultado.Falla($"El año del egreso debe estar entre 2000 y {anioActivo}.");
        }

        if (string.IsNullOrWhiteSpace(motivo))
        {
            return Resultado.Falla("Escriba el motivo de la corrección del egreso.");
        }

        var vigente = await _db.EgresosEstudiante
            .FirstOrDefaultAsync(e => e.EstudianteId == estudianteId && e.AnuladoEn == null);

        if (vigente is null)
        {
            return Resultado.Falla("El estudiante no tiene un egreso vigente que corregir.");
        }

        vigente.Anio = anio;
        vigente.CorregidoEn = ahora;
        vigente.CorregidoPor = funcionarioId;
        vigente.MotivoCorreccion = motivo.Trim();

        return new Resultado(true, $"Año del egreso corregido a {anio}.", anio, vigente);
    }

    /// <summary>
    /// Anula el egreso vigente con motivo. La fila se conserva como historial y
    /// el estudiante deja de aparecer como egresado.
    /// </summary>
    public async Task<Resultado> AnularAsync(
        int estudianteId,
        string? motivo,
        int funcionarioId,
        DateTimeOffset ahora)
    {
        if (string.IsNullOrWhiteSpace(motivo))
        {
            return Resultado.Falla("Escriba el motivo de la anulación del egreso.");
        }

        var vigente = await _db.EgresosEstudiante
            .FirstOrDefaultAsync(e => e.EstudianteId == estudianteId && e.AnuladoEn == null);

        if (vigente is null)
        {
            return Resultado.Falla("El estudiante no tiene un egreso vigente que anular.");
        }

        vigente.AnuladoEn = ahora;
        vigente.AnuladoPor = funcionarioId;
        vigente.MotivoAnulacion = motivo.Trim();

        return new Resultado(
            true,
            "Egreso anulado. El estudiante deja de aparecer como egresado de 8º básico.",
            vigente.Anio,
            vigente);
    }

    /// <summary>
    /// Anula el egreso vigente cuando el estudiante repite 8º básico: si sigue en
    /// el colegio, no puede quedar como egresado. Devuelve null si no había egreso.
    /// </summary>
    public async Task<EgresoEstudiante?> AnularPorRepeticionAsync(
        int estudianteId,
        int funcionarioId,
        DateTimeOffset ahora)
    {
        var vigente = await _db.EgresosEstudiante
            .FirstOrDefaultAsync(e => e.EstudianteId == estudianteId && e.AnuladoEn == null);

        if (vigente is null)
        {
            return null;
        }

        vigente.AnuladoEn = ahora;
        vigente.AnuladoPor = funcionarioId;
        vigente.MotivoAnulacion = MotivoRepeticion;

        return vigente;
    }
}
