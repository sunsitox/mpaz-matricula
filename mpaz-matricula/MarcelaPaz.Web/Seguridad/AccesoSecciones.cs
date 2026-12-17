using System.Security.Claims;

namespace MarcelaPaz.Web.Seguridad;

/// <summary>
/// Reglas de acceso por rol y permiso para secciones y acciones del portal.
/// </summary>
public static class AccesoSecciones
{
    public const string Certificados = "VerCertificados";
    public const string Enfermeria = "VerEnfermeria";
    public const string DescargaMatricula = "DescargarMatricula";

    public static bool PuedeDescargarMatricula(this ClaimsPrincipal usuario) =>
        usuario.IsInRole("SECRETARIA") || usuario.IsInRole("DIRECCION")
        || usuario.IsInRole("UTP") || usuario.IsInRole("CONVIVENCIA")
        || usuario.IsInRole("INSPECTORIA");

    public static bool PuedeVerObservacionesFamiliares(this ClaimsPrincipal usuario) =>
        usuario.IsInRole("UTP") || usuario.IsInRole("CONVIVENCIA")
        || usuario.IsInRole("PIE") || usuario.IsInRole("INSPECTORIA")
        || usuario.IsInRole("DIRECCION");

    public static bool PuedeVerReporteMatriculas(this ClaimsPrincipal usuario) =>
        usuario.IsInRole("CONVIVENCIA") || usuario.HasClaim("permiso", "GENERAL:EXPORTAR");

    public static bool PuedeVerEnfermeria(this ClaimsPrincipal usuario) =>
        !usuario.IsInRole("DIRECCION") && usuario.HasClaim("permiso", "MEDICACION:LEER");

    public static bool PuedeVerCertificados(this ClaimsPrincipal usuario) =>
        !usuario.IsInRole("TENS") && usuario.HasClaim("permiso", "DOCUMENTOS:LEER");

    public static bool PuedeVerActividad(this ClaimsPrincipal usuario) =>
        !usuario.IsInRole("INSPECTORIA") && usuario.HasClaim("permiso", "AUDITORIA:LEER");

    public static bool PuedeVerAlertas(this ClaimsPrincipal usuario) =>
        !usuario.IsInRole("TENS")
        && !usuario.IsInRole("INSPECTORIA")
        && !usuario.IsInRole("CONVIVENCIA")
        && !usuario.IsInRole("UTP")
        && (usuario.HasClaim("permiso", "AUTORIZACIONES:LEER")
            || usuario.HasClaim("permiso", "MEDICACION:LEER"));
}
