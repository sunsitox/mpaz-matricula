using System.Text.RegularExpressions;

namespace MarcelaPaz.Tests;

// Guarda contra la CSP de producción: script-src 'self' bloquea los manejadores
// en línea (onclick="…") y los bloques <script> sin src. Es un fallo silencioso:
// compila, la página carga, pero el navegador no ejecuta nada. Por eso se
// revisan las vistas en cada corrida.
public class VistasSinInlineTests
{
    // Un solo patrón para informar la línea exacta: bloque <script> sin src o
    // atributo on* dentro de una etiqueta. [^>]* cubre etiquetas de varias líneas.
    private static readonly Regex Inline = new(
        @"<script(?![^>]*\bsrc\s*=)[^>]*>"
        + @"|<[a-z][^>]*\son(?:click|dblclick|submit|change|load|error|input|focus|blur|keydown|keyup|keypress|mouseover|mouseout)\s*=",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    [Fact]
    public void Vistas_SinScriptsNiManejadoresInline()
    {
        var vistas = DirectorioVistas();
        var archivos = Directory.GetFiles(vistas, "*.cshtml", SearchOption.AllDirectories);

        Assert.NotEmpty(archivos);

        var hallazgos = new List<string>();

        foreach (var archivo in archivos)
        {
            var texto = File.ReadAllText(archivo);
            var relativa = Path.GetRelativePath(vistas, archivo).Replace('\\', '/');

            foreach (Match coincidencia in Inline.Matches(texto))
            {
                var linea = texto.Take(coincidencia.Index).Count(caracter => caracter == '\n') + 1;
                var contenido = texto[coincidencia.Index..]
                    .Split('\n')[0]
                    .Trim();

                hallazgos.Add($"{relativa}:{linea}: {contenido}");
            }
        }

        Assert.True(
            hallazgos.Count == 0,
            "La CSP de producción no permite scripts ni manejadores inline. "
            + "Muévalos a wwwroot/js/ux.js y enlace la vista con un atributo data-ux-*."
            + Environment.NewLine
            + string.Join(Environment.NewLine, hallazgos));
    }

    /// <summary>
    /// Sube desde bin/Debug/net10.0 hasta la carpeta de la solución y devuelve
    /// MarcelaPaz.Web/Views. Si no la encuentra, falla en vez de pasar en silencio.
    /// </summary>
    private static string DirectorioVistas()
    {
        var actual = new DirectoryInfo(AppContext.BaseDirectory);

        while (actual is not null)
        {
            var candidato = Path.Combine(actual.FullName, "MarcelaPaz.Web", "Views");

            if (Directory.Exists(candidato))
            {
                return candidato;
            }

            actual = actual.Parent;
        }

        throw new DirectoryNotFoundException(
            $"No se encontró MarcelaPaz.Web/Views partiendo de {AppContext.BaseDirectory}.");
    }
}
