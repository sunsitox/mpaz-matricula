namespace MarcelaPaz.Domain.Entidades;

/// <summary>
/// Constancia de egreso de 8º básico emitida por el portal (tabla
/// <c>constancia_egreso</c>, pasos/35). El folio identifica el papel y queda
/// asociado al registro del egreso. Mientras el texto y la firma no estén
/// aprobados por Dirección, la fila queda marcada como provisional.
/// </summary>
public class ConstanciaEgreso
{
    public int Id { get; set; }

    /// <summary>Folio impreso, único: CEG-año-correlativo (p. ej. CEG-2027-000014).</summary>
    public string Folio { get; set; } = string.Empty;

    /// <summary>Registro del egreso que respalda la constancia.</summary>
    public int EgresoId { get; set; }

    public int EstudianteId { get; set; }

    /// <summary>Año escolar en que terminó 8º básico.</summary>
    public short Anio { get; set; }

    public int? EmitidoPor { get; set; }

    public DateTimeOffset EmitidoEn { get; set; }

    public string? FirmanteNombre { get; set; }

    public string? FirmanteCargo { get; set; }

    /// <summary>El texto y la firma todavía no están aprobados por Dirección.</summary>
    public bool Provisional { get; set; } = true;

    public DateTimeOffset? AnuladoEn { get; set; }

    public int? AnuladoPor { get; set; }
}
