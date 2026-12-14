using MarcelaPaz.Web.Servicios;

namespace MarcelaPaz.Tests;

/// <summary>
/// Cambios del bloque A de seguridad: la validación pública del certificado
/// muestra iniciales y la pantalla Actividad explica en palabras los cambios
/// de rol, los restablecimientos de contraseña y los desbloqueos.
/// </summary>
public class SeguridadBloqueATests
{
    [Theory]
    [InlineData("Juan Pablo Pérez Muñoz", "J. P. M.")]
    [InlineData("Ana Soto", "A. S.")]
    [InlineData("Cher", "C.")]
    [InlineData("  María   José  Rojas  ", "M. J. R.")]
    public void Iniciales_MuestranPrimerNombreYDosApellidos(string nombre, string esperado)
    {
        Assert.Equal(esperado, NombreParcial.Iniciales(nombre));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Iniciales_VacioSinNombre(string? nombre)
    {
        Assert.Equal(string.Empty, NombreParcial.Iniciales(nombre));
    }

    [Fact]
    public void Iniciales_NoPublicanElNombreCompleto()
    {
        const string nombre = "Juan Pablo Pérez Muñoz";

        Assert.DoesNotContain("Pérez", NombreParcial.Iniciales(nombre), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{\"evento\":\"restablecer_contrasena\",\"funcionario\":7}", "Restableció una contraseña")]
    [InlineData("{\"evento\":\"cerrar_rol\",\"funcionario\":7,\"rol\":3}", "Cerró un rol de una cuenta")]
    [InlineData("{\"evento\":\"editar_funcionario\",\"cambios\":\"abrir_rol:2\"}", "Cambió el nombre o los roles de una cuenta")]
    public void ActividadResumen_TraduceLosEventosDeCuenta(string detalle, string esperado)
    {
        Assert.Equal(esperado, ActividadResumen.Describir("REEMPLAZAR", detalle));
    }

    [Theory]
    [InlineData("LEER", null)]
    [InlineData("DESCARGAR", null)]
    [InlineData("REEMPLAZAR", "{\"otro\":1}")]
    public void ActividadResumen_SinEventoNoInventaFrase(string accion, string? detalle)
    {
        Assert.Null(ActividadResumen.Describir(accion, detalle));
    }
}
