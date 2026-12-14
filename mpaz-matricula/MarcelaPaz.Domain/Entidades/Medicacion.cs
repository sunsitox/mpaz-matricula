namespace MarcelaPaz.Domain.Entidades;

/// <summary>
/// Orden médica vigente para un medicamento (tabla <c>prescripcion</c>, MAT-05).
/// Una autorización MEDICACION por medicamento; el trigger valida vigencia.
/// Base legal: Código Sanitario (DFL 725) arts. 112-113 y Decreto 90
/// (profesiones auxiliares): el TENS actúa con indicación y supervigilancia
/// médica, sin prescribir ni diagnosticar.
/// </summary>
public class Prescripcion
{
    public int Id { get; set; }

    public int EstudianteId { get; set; }

    public int AutorizacionId { get; set; }

    /// <summary>IMAGEN, CONVIVENCIA o MEDICACION; el esquema sólo acepta MEDICACION.</summary>
    public string TipoAutorizacion { get; set; } = "MEDICACION";

    public string Medicamento { get; set; } = string.Empty;

    public decimal DosisCantidad { get; set; }

    public string DosisUnidad { get; set; } = string.Empty;

    public string Via { get; set; } = string.Empty;

    public string Frecuencia { get; set; } = string.Empty;

    public string? Horario { get; set; }

    public string? Precauciones { get; set; }

    public string? MedicoNombre { get; set; }

    /// <summary>Escaneo de la orden médica; opcional (paso 45).</summary>
    public int? OrdenDocumentoId { get; set; }

    public DateOnly VigenteDesde { get; set; }

    public DateOnly VigenteHasta { get; set; }

    /// <summary>PENDIENTE_VALIDACION, VIGENTE, SUSPENDIDA o VENCIDA.</summary>
    public string Estado { get; set; } = "PENDIENTE_VALIDACION";

    /// <summary>Función que validó la orden; debe ser distinta de quien la cargó.</summary>
    public int? ValidadaPor { get; set; }

    public DateTimeOffset? ValidadaEn { get; set; }

    /// <summary>TENS que cargó la orden en el portal.</summary>
    public int? TensResponsableId { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public int Version { get; set; } = 1;
}

/// <summary>
/// Atención/evolución registrada por un TENS (tabla <c>atencion_tens</c>,
/// solo-inserción): fecha, alumno que llegó, motivo y tratamiento aplicado.
/// Es el libro de enfermería en la base; cubre las atenciones fuera de la
/// medicación con orden (curaciones, controles, malestares). Como la dosis,
/// es un registro administrativo, no una ficha clínica: el colegio no es
/// prestador de salud (Ley 20.584 y Decreto 41 no le aplican como régimen
/// propio). Conservación y acceso los define el sostenedor.
/// </summary>
public class AtencionTens
{
    public int Id { get; set; }

    public int EstudianteId { get; set; }

    public DateTimeOffset AtendidoEn { get; set; }

    public string Motivo { get; set; } = string.Empty;

    public string Tratamiento { get; set; } = string.Empty;

    public int TensId { get; set; }

    public int? CorrigeId { get; set; }

    public string? TensNombre { get; set; }
}

/// <summary>
/// Dosis efectivamente administrada por un TENS (tabla
/// <c>administracion_medicamento</c>, solo-inserción, MAT-05). Es un registro
/// administrativo de administración de medicamentos, no una ficha clínica:
/// el colegio no es prestador de salud (Ley 20.584 y Decreto 41 no le aplican
/// como régimen propio). Conservación y acceso los define el sostenedor.
/// </summary>
public class AdministracionMedicamento
{
    public int Id { get; set; }

    public int PrescripcionId { get; set; }

    public DateTimeOffset AdministradoEn { get; set; }

    public decimal DosisCantidad { get; set; }

    public string DosisUnidad { get; set; } = string.Empty;

    public int TensId { get; set; }

    public string? TensNombre { get; set; }

    public string? Incidencias { get; set; }
}
