namespace MarcelaPaz.Domain.Entidades;

/// <summary>
/// Egreso de 8º básico, último nivel del colegio (tabla
/// <c>egreso_estudiante</c>). Una fila por estudiante: fija el año escolar en
/// que terminó, la fecha del registro y el funcionario que lo registró, para
/// no depender sólo de la derivación desde la última matrícula.
/// </summary>
public class EgresoEstudiante
{
    public int Id { get; set; }

    public int EstudianteId { get; set; }

    /// <summary>Año escolar en que terminó 8º básico.</summary>
    public short Anio { get; set; }

    /// <summary>Momento del registro (UTC en la base).</summary>
    public DateTimeOffset RegistradoEn { get; set; }

    /// <summary>Funcionario que registró el egreso.</summary>
    public int RegistradoPor { get; set; }

    public string? Observacion { get; set; }

    /// <summary>Anulación del registro por error: el egreso deja de estar vigente.</summary>
    public DateTimeOffset? AnuladoEn { get; set; }

    public int? AnuladoPor { get; set; }

    public string? MotivoAnulacion { get; set; }

    /// <summary>Corrección del año, con su motivo y responsable.</summary>
    public DateTimeOffset? CorregidoEn { get; set; }

    public int? CorregidoPor { get; set; }

    public string? MotivoCorreccion { get; set; }

    /// <summary>El egreso cuenta como vigente: no está anulado.</summary>
    public bool EsVigente => AnuladoEn is null;
}
