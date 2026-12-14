namespace MarcelaPaz.Web.Seguridad;

/// <summary>
/// Detecta si un conjunto de permisos da acceso a datos de salud, medicación o
/// judiciales. Administración TI no tiene esos accesos con su propio rol; si se
/// agrega un rol temporal que sí los tiene, Dirección debe enterarse.
/// </summary>
public static class PermisosSensibles
{
    /// <summary>Áreas cuyo acceso se considera sensible para este aviso.</summary>
    public static readonly string[] Areas = { "SALUD", "MEDICACION", "JUDICIAL" };

    /// <summary>
    /// Recibe pares <c>AREA:ACCION</c> y devuelve <c>true</c> si alguno toca un
    /// área sensible. Un permiso de otra área no activa el aviso.
    /// </summary>
    public static bool TieneAccesoRestringido(IEnumerable<string> permisos)
    {
        foreach (var permiso in permisos)
        {
            var separador = permiso.IndexOf(':');

            if (separador <= 0)
            {
                continue;
            }

            var area = permiso[..separador].Trim().ToUpperInvariant();

            if (Areas.Contains(area, StringComparer.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
