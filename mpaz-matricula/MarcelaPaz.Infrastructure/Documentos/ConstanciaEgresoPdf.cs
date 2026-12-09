using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MarcelaPaz.Infrastructure.Documentos;

/// <summary>
/// Constancia de egreso de 8º básico en una sola página A4. Lleva los datos
/// del establecimiento emisor (nombre, RBD, reconocimiento y dirección), el
/// nombre y RUN del alumno, el curso y el año en que terminó 8º básico, el
/// folio, el lugar y la fecha, y la firma con su cargo.
///
/// El texto oficial y el cargo de la firma los define Dirección. Mientras no
/// estén configurados, el documento se imprime con la marca «provisional»,
/// para que no se confunda con un documento aprobado.
/// </summary>
public sealed class ConstanciaEgresoPdf : IDocument
{
    private static readonly string Azul = Colors.Blue.Darken3;
    private static readonly string Gris = Colors.Grey.Darken2;
    private static readonly string GrisClaro = Colors.Grey.Lighten2;

    private DocumentoConstanciaEgreso _constancia = null!;

    public ConstanciaEgresoPdf Generar(DocumentoConstanciaEgreso constancia)
    {
        _constancia = constancia;
        return this;
    }

    public byte[] Generar()
    {
        return Document.Create(Compose).GeneratePdf();
    }

    public void Compose(IDocumentContainer contenedor)
    {
        contenedor.Page(pagina =>
        {
            pagina.Size(PageSizes.A4);
            pagina.MarginLeft(56);
            pagina.MarginRight(56);
            pagina.MarginTop(42);
            pagina.MarginBottom(38);
            pagina.DefaultTextStyle(estilo => estilo.FontSize(12));

            pagina.Content().Element(Cuerpo);

            // La firma cierra la hoja: el contenido superior fluye libre y el
            // pie queda siempre abajo, con espacio para el timbre manual.
            pagina.Footer().Element(Pie);
        });
    }

    private void Cuerpo(IContainer contenedor)
    {
        contenedor.Column(columna =>
        {
            columna.Spacing(0);

            columna.Item().Element(Membrete);

            columna.Item().PaddingTop(8).Column(reglas =>
            {
                reglas.Item().LineHorizontal(2.4f).LineColor(Azul);
                reglas.Item().PaddingTop(2).LineHorizontal(0.7f).LineColor(GrisClaro);
            });

            columna.Item().PaddingTop(16).AlignCenter()
                .Text("CONSTANCIA DE EGRESO")
                .FontSize(20).Bold().FontColor(Azul).LetterSpacing(0.1f);

            columna.Item().PaddingTop(2).AlignCenter()
                .Text("8º año de educación básica")
                .FontSize(11).FontColor(Gris);

            columna.Item().PaddingTop(6).AlignCenter()
                .Text($"Folio N° {_constancia.Folio}")
                .FontSize(10.5f).FontColor(Gris).LetterSpacing(0.05f);

            if (_constancia.Provisional)
            {
                columna.Item().PaddingTop(14).AlignCenter().Element(NotaProvisional);
            }

            columna.Item().PaddingTop(24).Text(declaracion =>
            {
                declaracion.DefaultTextStyle(estilo => estilo.FontSize(12).LineHeight(1.6f));
                declaracion.AlignLeft();
                declaracion.Span("La Dirección del establecimiento deja constancia de que ");

                declaracion.Span(_constancia.AlumnoNombre.ToUpperInvariant()).Bold();
                declaracion.Span($", {_constancia.AlumnoDocumento}, ");

                declaracion.Span("terminó 8º año básico de educación básica en este establecimiento");

                if (!string.IsNullOrWhiteSpace(_constancia.Curso))
                {
                    declaracion.Span(", en el curso ");
                    declaracion.Span(_constancia.Curso).Bold();
                }

                declaracion.Span($", durante el año escolar {_constancia.Anio}.");
            });

            if (!string.IsNullOrWhiteSpace(_constancia.TextoOficial))
            {
                columna.Item().PaddingTop(14)
                    .Text(_constancia.TextoOficial!.Trim())
                    .FontSize(12).LineHeight(1.6f).AlignLeft();
            }

            columna.Item().PaddingTop(22)
                .Text(_constancia.LugarFecha).FontSize(12).AlignLeft();
        });
    }

    /// <summary>
    /// Marca visible mientras el texto y la firma no estén aprobados. Se
    /// mantiene discreta: el documento sirve, pero no se confunde con el
    /// aprobado por Dirección.
    /// </summary>
    private static void NotaProvisional(IContainer contenedor)
    {
        contenedor
            .Border(0.8f).BorderColor(GrisClaro)
            .Background(Colors.Grey.Lighten4)
            .PaddingVertical(6).PaddingHorizontal(10)
            .Text("Texto y firma provisionales: pendientes de aprobación por Dirección.")
            .FontSize(9.5f).Italic().FontColor(Gris);
    }

    /// <summary>
    /// Membrete: identifica al establecimiento emisor con los datos que lo
    /// hacen verificable (RBD y reconocimiento oficial).
    /// </summary>
    private void Membrete(IContainer contenedor)
    {
        contenedor.Row(fila =>
        {
            if (_constancia.Logo is { Length: > 0 })
            {
                fila.ConstantItem(64).AlignMiddle().Height(54)
                    .Image(_constancia.Logo).FitHeight();
            }

            fila.RelativeItem().AlignMiddle().Column(columna =>
            {
                columna.Item().Text(_constancia.Sostenedor.ToUpperInvariant())
                    .FontSize(8.5f).FontColor(Gris).LetterSpacing(0.15f);

                columna.Item().PaddingTop(1).Text(_constancia.Establecimiento)
                    .FontSize(15).Bold();

                if (!string.IsNullOrWhiteSpace(_constancia.Reconocimiento))
                {
                    columna.Item().Text(_constancia.Reconocimiento)
                        .FontSize(9).Italic().FontColor(Gris);
                }

                columna.Item().PaddingTop(2)
                    .Text($"{_constancia.Direccion} · RBD {_constancia.Rbd}")
                    .FontSize(9).FontColor(Gris);
            });
        });
    }

    private void Pie(IContainer contenedor)
    {
        contenedor.Column(pie =>
        {
            pie.Item().PaddingTop(10).LineHorizontal(0.6f).LineColor(GrisClaro);

            pie.Item().PaddingTop(14).Column(columna =>
            {
                columna.Item().AlignCenter().Width(232).LineHorizontal(0.9f).LineColor(Gris);
                columna.Item().PaddingTop(5).AlignCenter()
                    .Text("Dirección").FontSize(12.5f).SemiBold();
                columna.Item().AlignCenter()
                    .Text(_constancia.FirmanteCargo).FontSize(10.5f).FontColor(Gris);
            });

            if (_constancia.Provisional)
            {
                pie.Item().PaddingTop(10).AlignCenter()
                    .Text("Documento provisional. El texto y la firma oficiales están pendientes de definición por Dirección.")
                    .FontSize(8).FontColor(Gris);
            }
        });
    }
}
