namespace MarcelaPaz.Web.Models;

/// <summary>Estado de las matrículas del año (MAT-16).</summary>
public class ReporteMatriculas
{
    public int Anio { get; set; }

    public List<int> Anios { get; set; } = new();

    /// <summary>Conteo por estado, en orden de avance, más «Sin matrícula».</summary>
    public List<ResumenEstado> Resumen { get; set; } = new();

    public List<FilaMatricula> Filas { get; set; } = new();

    public class ResumenEstado
    {
        public string Estado { get; set; } = string.Empty;

        public int Total { get; set; }
    }

    public class FilaMatricula
    {
        public int EstudianteId { get; set; }

        public string Estudiante { get; set; } = string.Empty;

        public string Rut { get; set; } = string.Empty;

        public string? Curso { get; set; }

        public string Estado { get; set; } = string.Empty;

        public string Tipo { get; set; } = string.Empty;

        public string? Folio { get; set; }

        public int DocsPendientes { get; set; }
    }
}

/// <summary>Requisitos documentales pendientes del año (MAT-16).</summary>
public class ReporteFaltantes
{
    public int Anio { get; set; }

    public List<int> Anios { get; set; } = new();

    public List<FilaFaltante> Filas { get; set; } = new();

    public class FilaFaltante
    {
        public int EstudianteId { get; set; }

        public string Estudiante { get; set; } = string.Empty;

        public string Rut { get; set; } = string.Empty;

        public string? Curso { get; set; }

        public string TipoDocumento { get; set; } = string.Empty;

        public string Etiqueta { get; set; } = string.Empty;

        public DateTimeOffset RegistradoEn { get; set; }
    }
}

/// <summary>
/// Egresados de 8º básico por año (MAT-16). Sólo cuentan los egresos vigentes:
/// un egreso anulado no aparece ni como fila ni como año disponible.
/// </summary>
public class ReporteEgresados
{
    /// <summary>Año del reporte: el pedido o el más reciente con egresos. Null si no hay ninguno.</summary>
    public int? Anio { get; set; }

    /// <summary>Años con egresos vigentes, del más reciente al más antiguo.</summary>
    public List<int> Anios { get; set; } = new();

    /// <summary>Total de egresados vigentes por año, para todos los años.</summary>
    public List<ResumenAnio> Resumen { get; set; } = new();

    public List<FilaEgresado> Filas { get; set; } = new();

    public int Total => Filas.Count;

    public class ResumenAnio
    {
        public int Anio { get; set; }

        public int Total { get; set; }
    }

    public class FilaEgresado
    {
        public int EstudianteId { get; set; }

        public string Estudiante { get; set; } = string.Empty;

        public string Rut { get; set; } = string.Empty;

        public string? Curso { get; set; }

        public DateTimeOffset RegistradoEn { get; set; }
    }

    /// <summary>Egreso tal como llega de la base, antes de agrupar.</summary>
    public sealed record EgresoConsultado(
        int EstudianteId,
        string Estudiante,
        string Rut,
        string? Curso,
        int Anio,
        DateTimeOffset RegistradoEn,
        bool Anulado);

    /// <summary>
    /// Arma el reporte desde los egresos consultados. La agrupación por año y los
    /// totales se calculan sólo con los vigentes; si el año pedido no tiene
    /// egresos, el reporte queda vacío para ese año pero conserva los demás.
    /// </summary>
    public static ReporteEgresados Desde(IEnumerable<EgresoConsultado> egresos, int? anio)
    {
        var vigentes = egresos.Where(egreso => !egreso.Anulado).ToList();

        var reporte = new ReporteEgresados
        {
            Resumen = vigentes
                .GroupBy(egreso => egreso.Anio)
                .OrderByDescending(grupo => grupo.Key)
                .Select(grupo => new ResumenAnio { Anio = grupo.Key, Total = grupo.Count() })
                .ToList(),
        };

        reporte.Anios = reporte.Resumen.Select(fila => fila.Anio).ToList();

        var anioFinal = anio ?? (reporte.Anios.Count > 0 ? reporte.Anios[0] : (int?)null);
        reporte.Anio = anioFinal;

        if (anioFinal is null)
        {
            return reporte;
        }

        reporte.Filas = vigentes
            .Where(egreso => egreso.Anio == anioFinal)
            .OrderBy(egreso => egreso.Estudiante, StringComparer.CurrentCulture)
            .Select(egreso => new FilaEgresado
            {
                EstudianteId = egreso.EstudianteId,
                Estudiante = egreso.Estudiante,
                Rut = egreso.Rut,
                Curso = egreso.Curso,
                RegistradoEn = egreso.RegistradoEn,
            })
            .ToList();

        return reporte;
    }
}

/// <summary>
/// CSV separado por punto y coma (el que abre Excel en español) con BOM.
/// Escapa el separador, las comillas y neutraliza fórmulas al inicio.
/// </summary>
public static class CsvReporte
{
    public static string Campo(string? valor)
    {
        valor ??= string.Empty;

        if (valor.Length > 0 && "=+-@".Contains(valor[0]))
        {
            valor = "'" + valor;
        }

        return valor.Contains(';') || valor.Contains('"') || valor.Contains('\n') || valor.Contains('\r')
            ? "\"" + valor.Replace("\"", "\"\"") + "\""
            : valor;
    }

    public static string Linea(params string?[] campos) =>
        string.Join(";", campos.Select(Campo));

    public static string Matriculas(IEnumerable<ReporteMatriculas.FilaMatricula> filas)
    {
        var lineas = new List<string>
        {
            Linea("Estudiante", "RUT", "Curso", "Estado", "Tipo", "Folio", "DocsPendientes"),
        };

        lineas.AddRange(filas.Select(f => Linea(
            f.Estudiante, f.Rut, f.Curso ?? string.Empty, f.Estado, f.Tipo,
            f.Folio ?? string.Empty, f.DocsPendientes.ToString())));

        return string.Join("\r\n", lineas) + "\r\n";
    }

    public static string Egresados(IEnumerable<ReporteEgresados.FilaEgresado> filas)
    {
        var lineas = new List<string>
        {
            Linea("Estudiante", "RUT", "Curso", "RegistradoEn"),
        };

        lineas.AddRange(filas.Select(f => Linea(
            f.Estudiante, f.Rut, f.Curso ?? string.Empty,
            f.RegistradoEn.ToLocalTime().ToString("dd-MM-yyyy"))));

        return string.Join("\r\n", lineas) + "\r\n";
    }

    public static string Faltantes(IEnumerable<ReporteFaltantes.FilaFaltante> filas)
    {
        var lineas = new List<string>
        {
            Linea("Estudiante", "RUT", "Curso", "Documento", "RegistradoEn"),
        };

        lineas.AddRange(filas.Select(f => Linea(
            f.Estudiante, f.Rut, f.Curso ?? string.Empty, f.Etiqueta,
            f.RegistradoEn.ToLocalTime().ToString("dd-MM-yyyy"))));

        return string.Join("\r\n", lineas) + "\r\n";
    }
}
