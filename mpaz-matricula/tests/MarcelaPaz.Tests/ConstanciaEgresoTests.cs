using MarcelaPaz.Infrastructure.Documentos;
using MarcelaPaz.Web.Servicios;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace MarcelaPaz.Tests;

/// <summary>
/// Constancia de egreso: folio legible, el PDF se genera en una sola página y
/// el documento queda marcado como provisional mientras Dirección no defina el
/// texto y la firma.
/// </summary>
public class ConstanciaEgresoTests
{
    [Fact]
    public void Folio_EsCorrelativoDelAnioDelEgreso()
    {
        Assert.Equal("CEG-2027-000014", EmisionConstancia.FormatoFolio(2027, 14));
    }

    [Fact]
    public void Opciones_SinTextoNiCargo_QuedanPendientes()
    {
        var opciones = new ConstanciaEgresoOpciones();

        Assert.True(opciones.EstaPendiente);
    }

    [Fact]
    public void Opciones_ConTextoYCargo_YaNoEstanPendientes()
    {
        var opciones = new ConstanciaEgresoOpciones
        {
            TextoOficial = "Texto aprobado por Dirección.",
            FirmanteCargoOficial = "Directora",
        };

        Assert.False(opciones.EstaPendiente);
    }

    [Fact]
    public void Opciones_ConSoloTextoSiguePendiente()
    {
        var opciones = new ConstanciaEgresoOpciones { TextoOficial = "Texto aprobado por Dirección." };

        Assert.True(opciones.EstaPendiente);
    }

    [Fact]
    public void Pdf_Provisional_CabeEnUnaSolaPagina()
    {
        QuestPDF.Settings.License = LicenseType.Community;

        var documento = Muestra(provisional: true);
        var archivo = new ConstanciaEgresoPdf().Generar(documento).Generar();
        var paginas = ((IDocument)new ConstanciaEgresoPdf().Generar(documento)).GenerateImages();

        Assert.True(archivo.Length > 1000);
        Assert.Equal("%PDF"u8.ToArray(), archivo[..4]);
        Assert.Single(paginas);
    }

    [Fact]
    public void Pdf_ConTextoOficial_CabeEnUnaSolaPagina()
    {
        QuestPDF.Settings.License = LicenseType.Community;

        var documento = Muestra(provisional: false);
        var paginas = ((IDocument)new ConstanciaEgresoPdf().Generar(documento)).GenerateImages();

        Assert.Single(paginas);
    }

    public static DocumentoConstanciaEgreso Muestra(bool provisional = true) => new()
    {
        Sostenedor = "Servicio Local de Educación Pública Del Pino",
        Establecimiento = "Escuela Básica \"Escritora Marcela Paz\"",
        Rbd = "10571-6",
        Reconocimiento = "Reconocido oficialmente por el Ministerio de Educación de Chile",
        Direccion = "Ramón Liborio Carvallo 736, San Bernardo",
        AlumnoNombre = "Ana Ejemplo Prueba",
        AlumnoDocumento = "RUN 12.345.678-9",
        Curso = "8° A",
        Anio = 2026,
        LugarFecha = "San Bernardo, 10 de diciembre de 2026",
        TextoOficial = provisional ? null : "Texto aprobado por Dirección.",
        Provisional = provisional,
        FirmanteCargo = provisional ? "Director/a" : "Directora",
        Folio = "CEG-2026-000001",
        Logo = null,
    };
}
