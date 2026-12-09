namespace MarcelaPaz.Infrastructure.Documentos;

/// <summary>
/// Contenido de la constancia de egreso de 8º básico. Estructura plana: la
/// capa Web la arma desde el registro del egreso y este generador no consulta
/// la base de datos.
///
/// Lleva sólo lo que identifica al documento: establecimiento con RBD,
/// nombre y RUN del alumno, curso y año de egreso, folio, lugar y fecha, y la
/// firma. El texto oficial y el cargo de quien firma los define Dirección;
/// mientras no estén definidos, el documento sale marcado como provisional
/// (<see cref="Provisional"/>).
/// </summary>
public sealed class DocumentoConstanciaEgreso
{
    public required string Sostenedor { get; init; }

    public required string Establecimiento { get; init; }

    public required string Rbd { get; init; }

    public string? Reconocimiento { get; init; }

    public required string Direccion { get; init; }

    public required string AlumnoNombre { get; init; }

    /// <summary>Documento listo para imprimir: "RUN 25.889.900-8" o "IPE 123456".</summary>
    public required string AlumnoDocumento { get; init; }

    /// <summary>Curso en que terminó 8º básico («8° A»). Null si no está registrado.</summary>
    public string? Curso { get; init; }

    /// <summary>Año escolar en que terminó 8º básico.</summary>
    public required int Anio { get; init; }

    /// <summary>Ya formateado: "San Bernardo, 10 de diciembre de 2026".</summary>
    public required string LugarFecha { get; init; }

    /// <summary>
    /// Párrafo aprobado por Dirección, si ya está configurado. Null o vacío
    /// mientras no exista, y entonces el documento muestra la nota provisional.
    /// </summary>
    public string? TextoOficial { get; init; }

    /// <summary>El texto y la firma todavía no están aprobados por Dirección.</summary>
    public required bool Provisional { get; init; }

    /// <summary>Cargo impreso bajo la línea de firma.</summary>
    public required string FirmanteCargo { get; init; }

    public required string Folio { get; init; }

    public byte[]? Logo { get; init; }
}
