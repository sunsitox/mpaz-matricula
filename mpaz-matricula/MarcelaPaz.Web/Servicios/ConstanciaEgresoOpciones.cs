namespace MarcelaPaz.Web.Servicios;

/// <summary>
/// Texto y firma de la constancia de egreso de 8º básico (sección
/// <c>ConstanciaEgreso</c> de la configuración).
///
/// Estos valores los debe aprobar Dirección. Mientras falte el texto oficial o
/// el cargo de la firma, la constancia se emite marcada como provisional, y la
/// fila emitida queda con <c>provisional = true</c>.
/// </summary>
public sealed class ConstanciaEgresoOpciones
{
    /// <summary>Párrafo aprobado por Dirección. Vacío = constancia provisional.</summary>
    public string TextoOficial { get; set; } = string.Empty;

    /// <summary>Cargo que firma la constancia (por ejemplo «Directora»). Vacío = provisional.</summary>
    public string FirmanteCargoOficial { get; set; } = string.Empty;

    /// <summary>Nombre del firmante, si Dirección lo fija por configuración.</summary>
    public string FirmanteNombreOficial { get; set; } = string.Empty;

    /// <summary>Falta el texto o el cargo oficial: el documento sale provisional.</summary>
    public bool EstaPendiente =>
        string.IsNullOrWhiteSpace(TextoOficial) || string.IsNullOrWhiteSpace(FirmanteCargoOficial);
}

/// <summary>Folio de la constancia de egreso: CEG-año-correlativo.</summary>
public static class EmisionConstancia
{
    public static string FormatoFolio(int anio, int id) => $"CEG-{anio}-{id:D6}";
}
