using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarcelaPaz.Web.Controllers;

/// <summary>
/// Aviso de privacidad (Ley 19.628 vigente; Ley 21.719 desde el 15-10-2027).
/// Página pública: el texto definitivo lo aprueba el sostenedor y se configura en
/// <c>Privacidad:AvisoHtml</c>. Mientras no haya texto aprobado se muestra el
/// pendiente institucional, sin inventar un texto legal.
/// </summary>
[AllowAnonymous]
[Route("privacidad")]
public class PrivacidadController : Controller
{
    private readonly IConfiguration _configuracion;

    public PrivacidadController(IConfiguration configuracion)
    {
        _configuracion = configuracion;
    }

    [HttpGet("")]
    public IActionResult Index()
    {
        ViewData["AvisoHtml"] = _configuracion["Privacidad:AvisoHtml"];
        return View();
    }
}
