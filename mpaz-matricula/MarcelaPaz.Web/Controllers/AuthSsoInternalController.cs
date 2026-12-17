using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;
using System.Text;

namespace MarcelaPaz.Web.Controllers;

/// <summary>
/// Valida credenciales de funcionarios para el servicio SSO interno y emite un
/// token de corta duración.
/// </summary>
[ApiController]
[AllowAnonymous]
[IgnoreAntiforgeryToken]
[Route("api/internal/auth")]
public sealed class AuthSsoInternalController : ControllerBase
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly string _tokenEsperado;

    public AuthSsoInternalController(UserManager<IdentityUser> userManager, IConfiguration configuration)
    {
        _userManager = userManager;
        _tokenEsperado = (configuration["SsoServiceToken"] ?? string.Empty).Trim();
    }

    public sealed class ValidarCredencialRequest
    {
        public string Correo { get; set; } = string.Empty;
        public string Contrasena { get; set; } = string.Empty;
    }

    [HttpPost("validar-credencial")]
    public async Task<IActionResult> ValidarCredencial([FromBody] ValidarCredencialRequest? request)
    {
        var tokenRecibido = (Request.Headers["X-Service-Token"].FirstOrDefault() ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(_tokenEsperado) || !TokensIguales(tokenRecibido, _tokenEsperado))
            return Unauthorized(new { valido = false, error = "No autorizado" });

        var correo = (request?.Correo ?? string.Empty).Trim();
        var contrasena = request?.Contrasena ?? string.Empty;
        if (string.IsNullOrEmpty(correo) || string.IsNullOrEmpty(contrasena))
            return BadRequest(new { valido = false, error = "Credenciales incompletas" });

        var usuario = await _userManager.FindByEmailAsync(correo) ?? await _userManager.FindByNameAsync(correo);
        if (usuario is null)
            return Unauthorized(new { valido = false, error = "Credenciales inválidas" });

        if (usuario.LockoutEnd.HasValue && usuario.LockoutEnd.Value > DateTimeOffset.UtcNow)
            return Unauthorized(new { valido = false, error = "Cuenta bloqueada" });

        if (!await _userManager.CheckPasswordAsync(usuario, contrasena))
            return Unauthorized(new { valido = false, error = "Credenciales inválidas" });

        var emailFinal = usuario.Email ?? correo;
        var ssoToken = GenerarSsoToken(emailFinal, _tokenEsperado);

        return Ok(new
        {
            valido = true,
            email = emailFinal,
            userId = usuario.Id,
            ssoToken,
            redirectUrl = $"https://matricula.empaz.cl/Cuenta/SsoExterno?token={Uri.EscapeDataString(ssoToken)}"
        });
    }

    public static string GenerarSsoToken(string email, string secreto)
    {
        var expira = DateTimeOffset.UtcNow.AddMinutes(2).ToUnixTimeSeconds();
        var payload = $"{email}|{expira}";
        var firma = CalcularHmac(payload, secreto);
        return Convert.ToBase64String(Encoding.UTF8.GetBytes($"{payload}|{firma}"));
    }

    public static string? ValidarSsoToken(string? tokenBase64, string secreto)
    {
        if (string.IsNullOrWhiteSpace(tokenBase64) || string.IsNullOrWhiteSpace(secreto))
            return null;

        try
        {
            var raw = Encoding.UTF8.GetString(Convert.FromBase64String(tokenBase64));
            var partes = raw.Split('|');
            if (partes.Length != 3) return null;

            var email = partes[0];
            if (!long.TryParse(partes[1], out var expira)) return null;
            if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() > expira) return null;

            var firmaEsperada = CalcularHmac($"{email}|{expira}", secreto);
            return TokensIguales(partes[2], firmaEsperada) ? email : null;
        }
        catch
        {
            return null;
        }
    }

    private static string CalcularHmac(string texto, string secreto)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secreto));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(texto))).ToLowerInvariant();
    }

    private static bool TokensIguales(string a, string b) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));
}
