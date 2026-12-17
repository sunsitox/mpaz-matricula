using Npgsql;

namespace MarcelaPaz.Infrastructure.Persistence;

/// <summary>
/// Elige la cadena de conexión: usa la configurada y, si no responde, prueba
/// la conexión directa. La revalidación en caliente está en <see cref="ConexionViva"/>.
/// Si ninguna responde, conserva la configurada y deja un aviso.
/// </summary>
public static class ConexionBaseDatos
{
    /// <summary>
    /// Cadena definitiva y de dónde salió. <paramref name="EsRespaldo"/> indica
    /// que se está usando la conexión directa porque la principal no respondió.
    /// </summary>
    public sealed record Resultado(string Cadena, string Origen, bool EsRespaldo, string? Aviso);

    /// <param name="principal">Cadena configurada (camino principal).</param>
    /// <param name="directa">Conexión directa alternativa; si se omite, se deriva de la principal.</param>
    /// <param name="probar">
    /// Comprobación de una cadena. Se inyecta en las pruebas para no abrir
    /// conexiones reales; en ejecución abre la base y ejecuta SELECT 1.
    /// </param>
    public static Resultado Elegir(
        string? principal,
        string? directa = null,
        Func<string, bool>? probar = null)
    {
        if (string.IsNullOrWhiteSpace(principal))
        {
            throw new InvalidOperationException(
                "Configure ConnectionStrings:Default con la conexión a la base de datos.");
        }

        var cadenaPrincipal = DependencyInjection.NormalizarConexion(principal);
        var cadenaDirecta = string.IsNullOrWhiteSpace(directa)
            ? ConexionDirecta(cadenaPrincipal)
            : DependencyInjection.NormalizarConexion(directa);

        var comprobar = probar ?? Probar;

        if (comprobar(cadenaPrincipal))
        {
            return new Resultado(cadenaPrincipal, "conexión principal", false, null);
        }

        if (!string.Equals(cadenaDirecta, cadenaPrincipal, StringComparison.OrdinalIgnoreCase)
            && comprobar(cadenaDirecta))
        {
            return new Resultado(
                cadenaDirecta,
                "conexión directa (la conexión principal no respondió)",
                true,
                "La conexión principal no respondió; se está usando la conexión directa.");
        }

        return new Resultado(
            cadenaPrincipal,
            "conexión principal",
            false,
            "Ni la conexión principal ni la directa respondieron; se conserva la conexión configurada.");
    }

    /// <summary>
    /// Deriva la conexión directa quitando «-pooler» del host, si lo tiene.
    /// Una cadena que ya es directa se devuelve intacta.
    /// </summary>
    public static string ConexionDirecta(string cadena)
    {
        try
        {
            var constructor = new NpgsqlConnectionStringBuilder(cadena);
            var host = constructor.Host ?? string.Empty;

            if (host.IndexOf("-pooler", StringComparison.OrdinalIgnoreCase) < 0)
            {
                return cadena;
            }

            constructor.Host = host
                .Replace("-pooler.", ".", StringComparison.OrdinalIgnoreCase)
                .Replace("-pooler", string.Empty, StringComparison.OrdinalIgnoreCase);

            return constructor.ConnectionString;
        }
        catch (ArgumentException)
        {
            // Cadena con formato inesperado: no se puede derivar el respaldo.
            return cadena;
        }
    }

    /// <summary>
    /// Abre la base y ejecuta SELECT 1 con espera corta: sólo interesa saber si
    /// el camino responde ahora, no mantener la conexión abierta.
    /// </summary>
    internal static bool Probar(string cadena)
    {
        try
        {
            var constructor = new NpgsqlConnectionStringBuilder(cadena)
            {
                Timeout = 4,
                CommandTimeout = 6,
            };

            using var conexion = new NpgsqlConnection(constructor.ConnectionString);
            conexion.Open();

            using var comando = new NpgsqlCommand("SELECT 1", conexion);
            comando.ExecuteScalar();

            return true;
        }
        catch (Exception ex) when (ex is NpgsqlException
            or TimeoutException
            or ArgumentException
            or InvalidOperationException)
        {
            return false;
        }
    }
}
