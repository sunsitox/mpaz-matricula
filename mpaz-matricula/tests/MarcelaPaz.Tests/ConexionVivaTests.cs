using MarcelaPaz.Infrastructure.Persistence;

namespace MarcelaPaz.Tests;

/// <summary>
/// Conexión en caliente: al arrancar se elige la conexión principal y, si deja
/// de responder, el portal sigue por la conexión directa sin reiniciarse.
/// La comprobación de red se inyecta para no abrir conexiones.
/// </summary>
public class ConexionVivaTests
{
    private const string CadenaConPooler =
        "Host=ep-demo-pooler.ejemplo.test;Port=5432;Database=mpaz;"
        + "Username=usuario_prueba;Password=secreta;Ssl Mode=require";

    private static bool EsDirecta(string cadena) =>
        !cadena.Contains("-pooler", StringComparison.OrdinalIgnoreCase);

    [Fact]
    public void ArrancaPorPrincipal_SiResponde()
    {
        using var viva = new ConexionViva(CadenaConPooler, probar: _ => true);

        Assert.False(viva.EsRespaldo);
        Assert.Contains("-pooler", viva.CadenaActual);
        Assert.Null(viva.Aviso);
    }

    [Fact]
    public void ArrancaPorDirecta_SiLaPrincipalNoResponde()
    {
        using var viva = new ConexionViva(CadenaConPooler, probar: EsDirecta);

        Assert.True(viva.EsRespaldo);
        Assert.True(EsDirecta(viva.CadenaActual));
        Assert.NotNull(viva.Aviso);
    }

    [Fact]
    public void SiLaPrincipalCae_CambiaAlaDirectaSinReiniciar()
    {
        var principalViva = true;

        using var viva = new ConexionViva(
            CadenaConPooler,
            probar: cadena => EsDirecta(cadena) || principalViva);

        Assert.Contains("-pooler", viva.CadenaActual);

        principalViva = false;
        var quedoOperativa = viva.Verificar();

        Assert.True(quedoOperativa);
        Assert.True(viva.EsRespaldo);
        Assert.True(EsDirecta(viva.CadenaActual));
    }

    [Fact]
    public void SiLaDirectaCae_VuelveALaPrincipal()
    {
        var directaViva = true;
        var principalViva = false;

        using var viva = new ConexionViva(
            CadenaConPooler,
            probar: cadena => EsDirecta(cadena) ? directaViva : principalViva);

        // Arranca por la directa porque la conexión principal todavía no responde.
        Assert.True(viva.EsRespaldo);

        directaViva = false;
        principalViva = true;
        var quedoOperativa = viva.Verificar();

        Assert.True(quedoOperativa);
        Assert.False(viva.EsRespaldo);
        Assert.Contains("-pooler", viva.CadenaActual);
    }

    [Fact]
    public void SiNingunCaminoResponde_ConservaElQueTiene()
    {
        var todoVivo = true;

        using var viva = new ConexionViva(CadenaConPooler, probar: _ => todoVivo);
        var original = viva.CadenaActual;
        todoVivo = false;

        Assert.False(viva.Verificar());

        Assert.Equal(original, viva.CadenaActual);
    }
}
