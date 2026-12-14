namespace MarcelaPaz.Web.Servicios;

/// <summary>
/// Reglas de los indicadores del panel. Una matrícula anulada no cuenta en el
/// total del año, y «cerrada» significa firmada o confirmada. Todo lo demás
/// queda por cerrar, incluida la ficha generada y pendiente de firma: así
/// «cerradas más por cerrar» siempre da el total que muestra el panel.
/// </summary>
public static class ResumenPanel
{
    public const string Anulada = "ANULADA";

    /// <summary>Estados en que la matrícula del año ya está cerrada.</summary>
    public static readonly string[] Cerrados = { "FIRMADA", "CONFIRMADA" };

    public static bool EsCerrada(string? estado) =>
        estado is not null && Cerrados.Contains(estado, StringComparer.Ordinal);

    /// <summary>Una matrícula anulada no es trabajo del año ni queda por cerrar.</summary>
    public static bool CuentaEnElTotal(string? estado) =>
        !string.Equals(estado, Anulada, StringComparison.Ordinal);
}
