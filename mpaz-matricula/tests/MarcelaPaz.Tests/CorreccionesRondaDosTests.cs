using MarcelaPaz.Web.Controllers;
using MarcelaPaz.Web.Seguridad;
using MarcelaPaz.Web.Servicios;
using Microsoft.AspNetCore.Identity;

namespace MarcelaPaz.Tests;

/// <summary>
/// Segunda ronda de correcciones: el bloqueo no se extiende, el PDF filtra por
/// rol, el panel cierra sus cifras y Administración TI deja un rastro propio
/// cuando se cambia roles a sí misma.
/// </summary>
public class CorreccionesRondaDosTests
{
    // ── 2.13 Bloqueo de cuenta ──────────────────────────────────────────────

    [Fact]
    public void Bloqueo_VigenteNoSeExtiende()
    {
        var ahora = new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero);
        var usuario = new IdentityUser { LockoutEnd = ahora.AddMinutes(10) };

        Assert.True(BloqueoCuenta.EstaBloqueada(usuario, ahora));
        // Un minuto después sigue bloqueado y el plazo no cambió.
        Assert.True(BloqueoCuenta.EstaBloqueada(usuario, ahora.AddMinutes(1)));
        Assert.Equal(ahora.AddMinutes(10), usuario.LockoutEnd);
    }

    [Fact]
    public void Bloqueo_VencidoDejaEntrar()
    {
        var ahora = new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero);
        var usuario = new IdentityUser { LockoutEnd = ahora.AddMinutes(-1) };

        Assert.False(BloqueoCuenta.EstaBloqueada(usuario, ahora));
    }

    [Fact]
    public void Bloqueo_SinFechaNoEstaBloqueada()
    {
        Assert.False(BloqueoCuenta.EstaBloqueada(new IdentityUser(), DateTimeOffset.UtcNow));
    }

    // ── 1.1 Roles sensibles ─────────────────────────────────────────────────

    [Theory]
    [InlineData("SALUD:LEER")]
    [InlineData("MEDICACION:CREAR")]
    [InlineData("JUDICIAL:LEER")]
    public void PermisosSensibles_DetectaSaludMedicacionYJudicial(string permiso)
    {
        Assert.True(PermisosSensibles.TieneAccesoRestringido(new[] { "GENERAL:LEER", permiso }));
    }

    [Theory]
    [InlineData("GENERAL:LEER", "DOCUMENTOS:LEER", "ADMIN:ADMINISTRAR")]
    [InlineData("EGRESO:CREAR", "FAMILIA:LEER")]
    public void PermisosSensibles_NoAvisaPorOtrasAreas(params string[] permisos)
    {
        Assert.False(PermisosSensibles.TieneAccesoRestringido(permisos));
    }

    [Fact]
    public void PermisosSensibles_SinPermisosNoAvisa()
    {
        Assert.False(PermisosSensibles.TieneAccesoRestringido(Array.Empty<string>()));
        Assert.False(PermisosSensibles.TieneAccesoRestringido(new[] { "sin_separador" }));
    }

    [Theory]
    [InlineData("cambio_rol_propio", "Se agregó o cerró un rol a sí mismo")]
    [InlineData("aviso_direccion_rol_sensible", "Aviso a Dirección: se agregó un rol con acceso a salud, medicación o datos judiciales")]
    public void ActividadResumen_TraduceElCambioDeRolPropio(string evento, string esperado)
    {
        Assert.Equal(esperado, ActividadResumen.Describir("REEMPLAZAR", $"{{\"evento\":\"{evento}\"}}"));
    }

    // ── 1.2 PDF filtrado por rol ────────────────────────────────────────────

    private static Dictionary<string, string> DatosCompletos() => new()
    {
        ["nombres"] = "Ana",
        ["situación médica (SI/NO)"] = "SÍ",
        ["situación médica 1: detalle"] = "Alergia al maní",
        ["salida al baño (SI/NO)"] = "SÍ",
        ["PIE: diagnóstico"] = "TEL",
        ["retiro autorizado 1: nombre"] = "Pedro Soto",
        ["madre: nombre"] = "María Paz",
        ["autorización de uso de imagen (SI/NO)"] = "SÍ",
    };

    [Fact]
    public void FiltroPdf_SinPermisosSoloDejaLosDatosGenerales()
    {
        var filtrado = FiltroFichaImprimible.Filtrar(
            DatosCompletos(), new HashSet<string>(StringComparer.Ordinal) { "GENERAL:LEER" });

        Assert.Equal(new[] { "nombres" }, filtrado.Keys.ToArray());
    }

    [Fact]
    public void FiltroPdf_ConSaludDejaLaSaludYQuitaElResto()
    {
        var filtrado = FiltroFichaImprimible.Filtrar(
            DatosCompletos(),
            new HashSet<string>(StringComparer.Ordinal) { "GENERAL:LEER", "SALUD:LEER" });

        Assert.Contains("situación médica (SI/NO)", filtrado.Keys);
        Assert.Contains("situación médica 1: detalle", filtrado.Keys);
        Assert.Contains("salida al baño (SI/NO)", filtrado.Keys);
        Assert.DoesNotContain("PIE: diagnóstico", filtrado.Keys);
        Assert.DoesNotContain("madre: nombre", filtrado.Keys);
    }

    [Fact]
    public void FiltroPdf_ConTodosLosPermisosNoQuitaNada()
    {
        var datos = DatosCompletos();
        var permisos = new HashSet<string>(StringComparer.Ordinal)
        {
            "SALUD:LEER", "PIE:LEER", "RETIRO:LEER", "FAMILIA:LEER", "AUTORIZACIONES:LEER",
        };

        Assert.Equal(datos.Count, FiltroFichaImprimible.Filtrar(datos, permisos).Count);
    }

    [Fact]
    public void FiltroPdf_NoModificaElOriginal()
    {
        var datos = DatosCompletos();

        FiltroFichaImprimible.Filtrar(datos, new HashSet<string>(StringComparer.Ordinal));

        Assert.Equal(8, datos.Count);
    }

    // ── Órdenes médicas: carga y validación ────────────────────────────────

    [Fact]
    public void OrdenMedica_QuienLaCargoNoPuedeValidarla()
    {
        Assert.False(PrescripcionesController.PuedeValidar(7, 7));
    }

    [Fact]
    public void OrdenMedica_OtraPersonaPuedeValidarla()
    {
        Assert.True(PrescripcionesController.PuedeValidar(7, 8));
    }

    // ── 2.12 Panel ──────────────────────────────────────────────────────────

    [Theory]
    [InlineData("FIRMADA", true)]
    [InlineData("CONFIRMADA", true)]
    [InlineData("BORRADOR", false)]
    [InlineData("FICHA_GENERADA", false)]
    [InlineData("ANULADA", false)]
    public void Panel_SoloFirmadaYConfirmadaEstanCerradas(string estado, bool cerrada)
    {
        Assert.Equal(cerrada, ResumenPanel.EsCerrada(estado));
    }

    [Fact]
    public void Panel_CerradasMasPorCerrarIgualAlTotal()
    {
        var estados = new[] { "BORRADOR", "FICHA_GENERADA", "FIRMADA", "CONFIRMADA", "ANULADA" };
        var delAnio = estados.Where(ResumenPanel.CuentaEnElTotal).ToList();

        var cerradas = delAnio.Count(ResumenPanel.EsCerrada);
        var porCerrar = delAnio.Count(estado => !ResumenPanel.EsCerrada(estado));

        Assert.Equal(4, delAnio.Count);
        Assert.Equal(2, cerradas);
        Assert.Equal(2, porCerrar);
        Assert.Equal(delAnio.Count, cerradas + porCerrar);
    }

    [Fact]
    public void Panel_LaAnuladaNoCuenta()
    {
        Assert.False(ResumenPanel.CuentaEnElTotal("ANULADA"));
        Assert.True(ResumenPanel.CuentaEnElTotal("BORRADOR"));
        Assert.True(ResumenPanel.CuentaEnElTotal(null));
    }
}
