using MarcelaPaz.Web.Servicios;

namespace MarcelaPaz.Tests;

/// <summary>
/// La escuela trabaja en hora de Chile: la base guarda UTC y el formulario
/// envía «datetime-local» sin zona. Estas pruebas fijan esa lectura.
/// </summary>
public class HoraChileTests
{
    [Fact]
    public void Interpretar_SinZona_LeeLaHoraComoChile()
    {
        var cuando = HoraChile.Interpretar("2026-12-06T22:45");

        // Diciembre en Chile continental: UTC-3.
        Assert.Equal(new DateTime(2026, 12, 7, 1, 45, 0, DateTimeKind.Utc), cuando.UtcDateTime);
        Assert.Equal("06-12-2026 22:45", HoraChile.AHoraLocal(cuando).ToString("dd-MM-yyyy HH:mm"));
    }

    [Fact]
    public void Interpretar_TextoIlegible_UsaElMomentoActual()
    {
        var antes = DateTimeOffset.UtcNow.AddMinutes(-1);
        var cuando = HoraChile.Interpretar("no es una fecha");

        Assert.InRange(cuando, antes, DateTimeOffset.UtcNow.AddMinutes(1));
    }

    [Fact]
    public void IdaYVuelta_ConservaLaHoraLocal()
    {
        var local = new DateTime(2026, 7, 15, 8, 30, 0);
        var vuelta = HoraChile.AHoraLocal(HoraChile.AUtc(local));

        // Julio en Chile continental: UTC-4.
        Assert.Equal(TimeSpan.FromHours(-4), vuelta.Offset);
        Assert.Equal(local, vuelta.DateTime);
    }

    [Fact]
    public void EsHoy_ReconoceElDiaDeChile()
    {
        Assert.True(HoraChile.EsHoy(DateTimeOffset.UtcNow));
    }
}
