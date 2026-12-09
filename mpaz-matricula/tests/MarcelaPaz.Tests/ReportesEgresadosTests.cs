using MarcelaPaz.Web.Models;

namespace MarcelaPaz.Tests;

// Aceptación del reporte de egresados por año (MAT-16): agrupación por año,
// exclusión de egresos anulados y totales por año.
public class ReportesEgresadosTests
{
    private static ReporteEgresados.EgresoConsultado Egreso(
        int estudianteId,
        string nombre,
        int anio,
        bool anulado = false,
        string rut = "12.345.678-9",
        string? curso = "8° A") =>
        new(estudianteId, nombre, rut, curso, anio, new DateTimeOffset(anio, 12, 10, 12, 0, 0, TimeSpan.Zero), anulado);

    [Fact]
    public void AgrupaPorAnioYCuentaSoloVigentes()
    {
        var reporte = ReporteEgresados.Desde(
            [
                Egreso(1, "Ana Soto", 2026),
                Egreso(2, "Luis Pardo", 2026),
                Egreso(3, "Ema Rivas", 2025),
                Egreso(4, "Iván Mora", 2024, anulado: true),
            ],
            anio: null);

        Assert.Equal([2026, 2025], reporte.Anios);
        Assert.Equal(2, reporte.Resumen.Count);
        Assert.Equal(2, reporte.Resumen[0].Total);
        Assert.Equal(2026, reporte.Resumen[0].Anio);
        Assert.Equal(1, reporte.Resumen[1].Total);
        Assert.Equal(2025, reporte.Resumen[1].Anio);
    }

    [Fact]
    public void EgresoAnuladoNoCuentaNiComoAnioNiComoFila()
    {
        var reporte = ReporteEgresados.Desde(
            [
                Egreso(1, "Ana Soto", 2025),
                Egreso(2, "Luis Pardo", 2025, anulado: true),
                Egreso(3, "Ema Rivas", 2024, anulado: true),
            ],
            anio: 2025);

        Assert.Equal([2025], reporte.Anios);
        Assert.Single(reporte.Filas);
        Assert.Equal(1, reporte.Total);
        Assert.Equal("Ana Soto", reporte.Filas[0].Estudiante);

        var soloAnulados = ReporteEgresados.Desde([Egreso(9, "Iván Mora", 2023, anulado: true)], anio: null);

        Assert.Empty(soloAnulados.Anios);
        Assert.Empty(soloAnulados.Resumen);
        Assert.Empty(soloAnulados.Filas);
        Assert.Null(soloAnulados.Anio);
        Assert.Equal(0, soloAnulados.Total);
    }

    [Fact]
    public void SinAnioPedidoTomaElMasRecienteYOrdenaPorNombre()
    {
        var reporte = ReporteEgresados.Desde(
            [
                Egreso(1, "Zoe Vera", 2026),
                Egreso(2, "Ana Soto", 2026),
                Egreso(3, "Ema Rivas", 2025),
            ],
            anio: null);

        Assert.Equal(2026, reporte.Anio);
        Assert.Equal(2, reporte.Total);
        Assert.Equal(["Ana Soto", "Zoe Vera"], reporte.Filas.Select(f => f.Estudiante));
    }

    [Fact]
    public void AnioPedidoFiltraSusFilasYConservaElResumenCompleto()
    {
        var reporte = ReporteEgresados.Desde(
            [
                Egreso(1, "Ana Soto", 2026),
                Egreso(2, "Luis Pardo", 2025),
                Egreso(3, "Ema Rivas", 2025),
            ],
            anio: 2025);

        Assert.Equal(2025, reporte.Anio);
        Assert.Equal(2, reporte.Total);
        Assert.All(reporte.Filas, fila => Assert.Equal("8° A", fila.Curso));
        Assert.Equal([2026, 2025], reporte.Anios);
    }

    [Fact]
    public void AnioSinEgresosQuedaVacioSinPerderLosDemas()
    {
        var reporte = ReporteEgresados.Desde(
            [
                Egreso(1, "Ana Soto", 2026),
                Egreso(2, "Luis Pardo", 2025),
            ],
            anio: 2020);

        Assert.Equal(2020, reporte.Anio);
        Assert.Empty(reporte.Filas);
        Assert.Equal(0, reporte.Total);
        Assert.Equal([2026, 2025], reporte.Anios);
        Assert.Equal(2, reporte.Resumen.Count);
    }

    [Fact]
    public void SinEgresosElReporteQuedaSinAnio()
    {
        var reporte = ReporteEgresados.Desde([], anio: null);

        Assert.Null(reporte.Anio);
        Assert.Empty(reporte.Anios);
        Assert.Empty(reporte.Resumen);
        Assert.Empty(reporte.Filas);
        Assert.Equal(0, reporte.Total);
    }

    [Fact]
    public void CsvEgresados_EncabezadoYFilas()
    {
        var reporte = ReporteEgresados.Desde(
            [
                Egreso(1, "Ana Soto", 2026),
                Egreso(2, "Luis; Pardo", 2026, rut: "9.876.543-2", curso: null),
            ],
            anio: 2026);

        var lineas = CsvReporte.Egresados(reporte.Filas)
            .Split("\r\n", StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(3, lineas.Length);
        Assert.Equal("Estudiante;RUT;Curso;RegistradoEn", lineas[0]);
        Assert.Contains("Ana Soto", lineas[1]);
        Assert.Contains("10-12-2026", lineas[1]);
        Assert.Contains("\"Luis; Pardo\"", lineas[2]);
    }
}
