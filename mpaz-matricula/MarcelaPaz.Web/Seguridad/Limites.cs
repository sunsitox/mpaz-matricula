namespace MarcelaPaz.Web.Seguridad;

/// <summary>
/// Nombres de las políticas de límite de solicitudes registradas en
/// <c>Program.cs</c>. Se nombran una sola vez para que el límite y la acción
/// que lo usa no se separen por un texto distinto.
/// </summary>
public static class Limites
{
    /// <summary>Intentos de inicio de sesión: 100 cada 5 minutos por IP.</summary>
    public const string Login = "login";

    /// <summary>Páginas públicas sin sesión (validación de certificados): 30 cada 5 minutos por IP.</summary>
    public const string Publica = "publico";
}
