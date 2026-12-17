using MarcelaPaz.Infrastructure.Persistence;

namespace MarcelaPaz.Tests;

/// <summary>
/// La conexión tiene dos caminos: la cadena configurada primero y la conexión
/// directa como alternativa. La comprobación se inyecta para no abrir conexiones.
/// </summary>
public class ConexionBaseDatosTests
{
    private const string CadenaConPooler =
        "Host=ep-demo-pooler.ejemplo.test;Port=5432;Database=mpaz;"
        + "Username=usuario_prueba;Password=secreta;Ssl Mode=require";

    [Fact]
    public void PrincipalResponde_SeUsaSinRespaldo()
    {
        var resultado = ConexionBaseDatos.Elegir(CadenaConPooler, probar: _ => true);

        Assert.False(resultado.EsRespaldo);
        Assert.Null(resultado.Aviso);
        Assert.Contains("-pooler", resultado.Cadena);
    }

    [Fact]
    public void PrincipalNoResponde_SeUsaLaConexionDirecta()
    {
        var probadas = new List<string>();

        var resultado = ConexionBaseDatos.Elegir(CadenaConPooler, probar: cadena =>
        {
            probadas.Add(cadena);
            return !cadena.Contains("-pooler", StringComparison.OrdinalIgnoreCase);
        });

        Assert.True(resultado.EsRespaldo);
        Assert.Equal(2, probadas.Count);
        Assert.DoesNotContain("-pooler", resultado.Cadena);
        Assert.Contains("ep-demo.ejemplo.test", resultado.Cadena);
        // El respaldo se deriva de la principal: no se repiten credenciales.
        Assert.Contains("Password=secreta", resultado.Cadena);
    }

    [Fact]
    public void NingunCaminoResponde_ConservaLaPrincipalYAvisa()
    {
        var resultado = ConexionBaseDatos.Elegir(CadenaConPooler, probar: _ => false);

        Assert.False(resultado.EsRespaldo);
        Assert.Contains("-pooler", resultado.Cadena);
        Assert.NotNull(resultado.Aviso);
    }

    [Fact]
    public void ConexionDirectaExplicita_MandaSobreLaDerivada()
    {
        const string directa =
            "Host=otro-host.ejemplo.test;Port=5432;Database=mpaz;"
            + "Username=usuario_prueba;Password=secreta;Ssl Mode=require";

        var resultado = ConexionBaseDatos.Elegir(
            CadenaConPooler,
            directa,
            probar: cadena => cadena.Contains("otro-host", StringComparison.Ordinal));

        Assert.True(resultado.EsRespaldo);
        Assert.Contains("otro-host", resultado.Cadena);
    }

    [Fact]
    public void SinConfiguracion_IndicaQueFaltaLaCadena()
    {
        var error = Assert.Throws<InvalidOperationException>(
            () => ConexionBaseDatos.Elegir(null, probar: _ => true));

        Assert.Contains("ConnectionStrings:Default", error.Message);
    }
}
