using Microsoft.AspNetCore.Identity;

namespace MarcelaPaz.Web.Seguridad;

/// <summary>
/// Estado del bloqueo por intentos fallidos de una cuenta de Identity.
///
/// El portal comprueba el bloqueo <b>antes</b> de revisar la contraseña. Así un
/// intento nuevo mientras la cuenta está bloqueada no vuelve a contar ni
/// alarga el plazo: quien conoce el correo no puede mantener la cuenta
/// bloqueada para siempre probando cada quince minutos.
/// </summary>
public static class BloqueoCuenta
{
    /// <summary>Indica si la cuenta sigue bloqueada en el instante indicado.</summary>
    public static bool EstaBloqueada(IdentityUser usuario, DateTimeOffset ahora) =>
        usuario.LockoutEnd is DateTimeOffset fin && fin > ahora;
}
