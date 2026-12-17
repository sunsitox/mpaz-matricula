namespace MarcelaPaz.Web.Models;

/// <summary>
/// Filtros activos del listado de alumnos y sus opciones. La matrícula que se
/// consulta es la del año seleccionado.
/// </summary>
public class FiltroAlumnos
{
    /// <summary>Año consultado: el activo por omisión, o uno anterior desde el selector.</summary>
    public int Anio { get; set; }

    /// <summary>Años disponibles en el selector, del más reciente al más antiguo.</summary>
    public List<int> Anios { get; set; } = new();

    /// <summary>Nombre o RUN, con o sin puntos.</summary>
    public string? Texto { get; set; }

    public string? Curso { get; set; }

    public string? Estado { get; set; }

    /// <summary>Muestra sólo las matrículas con ficha o documentos pendientes (MAT-11).</summary>
    public bool SoloPendientes { get; set; }

    /// <summary>Columna por la que está ordenado el listado.</summary>
    public string Orden { get; set; } = "nombre";

    /// <summary>«asc» o «desc».</summary>
    public string Direccion { get; set; } = "asc";

    /// <summary>Sólo la página actual del listado, no el padrón completo.</summary>
    public List<AlumnoListado> Alumnos { get; set; } = new();

    /// <summary>Total de alumnos filtrados, sin paginar.</summary>
    public int TotalAlumnos { get; set; }

    /// <summary>Página actual, desde 1.</summary>
    public int Pagina { get; set; } = 1;

    /// <summary>Alumnos por página.</summary>
    public int TamanoPagina { get; set; } = 50;

    public int TotalPaginas => TamanoPagina <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(TotalAlumnos / (double)TamanoPagina));

    public bool HayAnterior => Pagina > 1;

    public bool HaySiguiente => Pagina < TotalPaginas;

    /// <summary>Primer alumno visible de la página (0 si no hay resultados).</summary>
    public int Desde => TotalAlumnos == 0 ? 0 : (Pagina - 1) * TamanoPagina + 1;

    /// <summary>Último alumno visible de la página (0 si no hay resultados).</summary>
    public int Hasta => Math.Min(Pagina * TamanoPagina, TotalAlumnos);

    public List<string> Cursos { get; set; } = new();

    public List<string> Estados { get; set; } = new();

    public bool TieneFiltros =>
        !string.IsNullOrWhiteSpace(Texto)
        || !string.IsNullOrWhiteSpace(Curso)
        || !string.IsNullOrWhiteSpace(Estado)
        || SoloPendientes;
}

/// <summary>
/// Estados del listado de alumnos y su filtro. El egresado no es un estado de
/// matrícula: se agrega al final de la lista y se distingue de «Sin matrícula».
/// </summary>
public static class EstadosListado
{
    public const string Egresado = "Egresado";

    public const string SinMatricula = "Sin matrícula";

    /// <summary>
    /// Opciones del selector de estado: los estados de matrícula presentes en el
    /// año, después «Egresado» y al final «Sin matrícula». Cada uno aparece sólo
    /// si hay al menos un alumno que lo cumple, para que ningún filtro quede vacío.
    /// </summary>
    public static List<string> Opciones(IEnumerable<AlumnoListado> alumnos)
    {
        var lista = alumnos.ToList();

        var estados = lista
            .Where(alumno => alumno.TieneMatricula)
            .Select(alumno => alumno.Estado!)
            .Distinct()
            .OrderBy(estado => estado, StringComparer.CurrentCulture)
            .ToList();

        if (lista.Any(alumno => alumno.EsEgresado))
        {
            estados.Add(Egresado);
        }

        // «Sin matrícula» no incluye a los egresados: tienen su propio estado.
        if (lista.Any(alumno => !alumno.TieneMatricula && !alumno.EsEgresado))
        {
            estados.Add(SinMatricula);
        }

        return estados;
    }

    /// <summary>Aplica el filtro de estado; vacío no filtra.</summary>
    public static IEnumerable<AlumnoListado> Filtrar(IEnumerable<AlumnoListado> alumnos, string? estado) =>
        string.IsNullOrWhiteSpace(estado)
            ? alumnos
            : alumnos.Where(alumno => alumno.EstadoTexto == estado);
}
