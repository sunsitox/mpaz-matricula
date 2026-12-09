using System.Globalization;

namespace MarcelaPaz.Web.Servicios;

/// <summary>
/// Hora de Chile para el libro TENS. La base guarda los instantes en UTC
/// (timestamptz) y el colegio trabaja en hora local; el formulario envía un
/// «datetime-local» sin zona, que debe leerse como hora de Chile y no como la
/// zona del servidor: en producción el servidor corre en UTC.
/// </summary>
public static class HoraChile
{
    /// <summary>Zona del colegio: IANA en Linux, nombre de Windows en Windows.</summary>
    private static readonly TimeZoneInfo Zona = ResolverZona();

    private static TimeZoneInfo ResolverZona()
    {
        foreach (var id in new[] { "America/Santiago", "Pacific SA Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        // Sin base de zonas disponible: Chile continental sin horario de verano.
        return TimeZoneInfo.CreateCustomTimeZone("Chile", TimeSpan.FromHours(-4), "Chile", "Chile");
    }

    private static DateTimeOffset Ahora => TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, Zona);

    private static DateOnly Hoy => DateOnly.FromDateTime(Ahora.DateTime);

    /// <summary>Inicio del día de hoy en Chile, en UTC para comparar con la base.</summary>
    public static DateTimeOffset InicioDeHoyUtc => AUtc(Hoy.ToDateTime(TimeOnly.MinValue));

    /// <summary>Convierte una fecha y hora de Chile (sin zona) al instante UTC que se guarda.</summary>
    public static DateTimeOffset AUtc(DateTime horaLocal)
    {
        var local = DateTime.SpecifyKind(horaLocal, DateTimeKind.Unspecified);

        // GetUtcOffset no falla con la hora que no existe al adelantar el reloj.
        return new DateTimeOffset(local, Zona.GetUtcOffset(local)).ToUniversalTime();
    }

    /// <summary>Un instante guardado en UTC, expresado en hora de Chile.</summary>
    public static DateTimeOffset AHoraLocal(DateTimeOffset instante) =>
        TimeZoneInfo.ConvertTime(instante, Zona);

    /// <summary>¿El instante cae en el día de hoy de Chile?</summary>
    public static bool EsHoy(DateTimeOffset instante) =>
        DateOnly.FromDateTime(AHoraLocal(instante).DateTime) == Hoy;

    /// <summary>
    /// Lee la fecha y hora del formulario (sin zona) como hora de Chile; si
    /// viene vacía o ilegible, usa el momento del registro.
    /// </summary>
    public static DateTimeOffset Interpretar(string? texto) =>
        DateTime.TryParse(texto, CultureInfo.CurrentCulture, DateTimeStyles.None, out var local)
            ? AUtc(local)
            : DateTimeOffset.UtcNow;
}
