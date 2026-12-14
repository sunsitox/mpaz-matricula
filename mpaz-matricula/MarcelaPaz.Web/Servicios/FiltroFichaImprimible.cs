namespace MarcelaPaz.Web.Servicios;

/// <summary>
/// Quita del PDF de la ficha los bloques que la sesión no puede leer (S-02).
/// La pantalla ya se limita por permiso; la descarga no debe entregar más que
/// la pantalla. Recibe los permisos de la sesión para poder probarlo sin
/// construir un controlador.
/// </summary>
public static class FiltroFichaImprimible
{
    /// <summary>
    /// Devuelve una copia de <paramref name="datos"/> sin los campos de las
    /// áreas que no están en <paramref name="permisos"/> (pares AREA:ACCION).
    /// </summary>
    public static Dictionary<string, string> Filtrar(
        IReadOnlyDictionary<string, string> datos,
        IReadOnlySet<string> permisos)
    {
        var copia = new Dictionary<string, string>(datos);

        if (!permisos.Contains("SALUD:LEER"))
        {
            copia.Remove("autorización de paracetamol (SI/NO)");
            copia.Remove("situación médica (SI/NO)");
            copia.Remove("salida al baño (SI/NO)");
            QuitarPrefijo(copia, "situación médica ");
        }

        if (!permisos.Contains("PIE:LEER"))
        {
            QuitarPrefijo(copia, "PIE: ");
        }

        if (!permisos.Contains("RETIRO:LEER"))
        {
            QuitarPrefijo(copia, "retiro autorizado ");
            copia.Remove("salida solo al finalizar jornada (SI/NO)");
        }

        if (!permisos.Contains("FAMILIA:LEER"))
        {
            QuitarPrefijo(copia, "madre: ");
            QuitarPrefijo(copia, "padre: ");
            QuitarPrefijo(copia, "apoderado principal: ");
            QuitarPrefijo(copia, "apoderado secundario: ");
            QuitarPrefijo(copia, "contacto emergencia ");
            copia.Remove("restricción madre (SI/NO)");
            copia.Remove("restricción madre: tipo");
            copia.Remove("restricción madre: detalle");
            copia.Remove("restricción padre (SI/NO)");
            copia.Remove("restricción padre: tipo");
            copia.Remove("restricción padre: detalle");
        }

        if (!permisos.Contains("AUTORIZACIONES:LEER"))
        {
            copia.Remove("autorización de paracetamol (SI/NO)");
            copia.Remove("autorización de uso de imagen (SI/NO)");
            copia.Remove("autorización de convivencia escolar (SI/NO)");
        }

        return copia;
    }

    private static void QuitarPrefijo(Dictionary<string, string> datos, string prefijo)
    {
        foreach (var clave in datos.Keys.Where(clave => clave.StartsWith(prefijo, StringComparison.Ordinal)).ToList())
        {
            datos.Remove(clave);
        }
    }
}
