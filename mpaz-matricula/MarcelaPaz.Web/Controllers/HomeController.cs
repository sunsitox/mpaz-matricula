using System.Data.Common;
using MarcelaPaz.Web.Models;
using MarcelaPaz.Web.Seguridad;
using MarcelaPaz.Web.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarcelaPaz.Web.Controllers;

/// <summary>
/// Panel de gestión, registro de actividad y enlaces oficiales.
/// </summary>
[Authorize]
public class HomeController : Controller
{
    private readonly PanelIndicadores _panel;
    private readonly AnioEscolar _anios;
    private readonly IAuditoriaAcceso _auditoria;

    public HomeController(PanelIndicadores panel, AnioEscolar anios, IAuditoriaAcceso auditoria)
    {
        _panel = panel;
        _anios = anios;
        _auditoria = auditoria;
    }

    /// <summary>
    /// Panel de gestión. Sin año en la URL muestra el año con matrícula activa;
    /// con <c>?anio=</c> permite revisar un año anterior.
    /// </summary>
    public async Task<IActionResult> Index(int? anio)
    {
        var anioConsulta = await _anios.ResolverAsync(anio);

        ViewData["Anios"] = await _anios.ListarAsync();

        if (anioConsulta is null)
        {
            return View(new PanelInicio
            {
                Anio = 0,
                Error = "No hay un año escolar con matrícula activa. Secretaría o Dirección debe definirlo en Configuración → Año escolar.",
            });
        }

        try
        {
            var puedeVerAlertas = User.PuedeVerAlertas();
            return View(await _panel.CargarAsync(
                anioConsulta.Value,
                puedeVerAlertas && User.HasClaim("permiso", "AUTORIZACIONES:LEER"),
                puedeVerAlertas && User.HasClaim("permiso", "MEDICACION:LEER")));
        }
        catch (Exception ex) when (ex is DbException or InvalidOperationException)
        {
            // Sin base el portal sigue abriendo: el panel muestra el aviso y ceros.
            return View(new PanelInicio
            {
                Anio = anioConsulta.Value,
                Error = "No se pudieron leer los indicadores: revise la conexión con la base de datos.",
            });
        }
    }

    /// <summary>
    /// Registro de actividad del portal en su propia página: el panel queda
    /// para los indicadores y las acciones del día a día.
    /// </summary>
    public async Task<IActionResult> Actividad()
    {
        // El registro de accesos dice quién consultó qué área: es auditoría y
        // exige el permiso de auditoría, no basta con tener sesión.
        if (!User.PuedeVerActividad())
        {
            await _auditoria.RegistrarAsync(
                "DENEGADO",
                "AUDITORIA",
                "home_actividad",
                detalle: "{\"permiso_requerido\":\"AUDITORIA:LEER\"}");

            return Forbid();
        }

        try
        {
            return View(new ActividadPanel { Accesos = await _panel.ActividadAsync(100) });
        }
        catch (Exception ex) when (ex is DbException or InvalidOperationException)
        {
            return View(new ActividadPanel
            {
                Error = "No se pudo leer el registro de actividad: revise la conexión con la base de datos.",
            });
        }
    }

    /// <summary>
    /// Enlaces informativos a los sitios oficiales de la sección 12 del
    /// levantamiento: abren en otra pestaña y no reciben datos del portal.
    /// </summary>
    public IActionResult EnlacesOficiales()
    {
        ViewData["Title"] = "Enlaces oficiales";
        return View();
    }

    [AllowAnonymous]
    public IActionResult Error() => View();
}
