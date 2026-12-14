namespace MarcelaPaz.Web.Models;

/// <summary>Listado de órdenes médicas (MAT-05): las que esperan validación y las vigentes.</summary>
public class OrdenesMedicasPagina
{
    public List<OrdenMedicaFila> Ordenes { get; set; } = new();

    /// <summary>todas, pendientes o vigentes.</summary>
    public string Estado { get; set; } = "todas";

    public int Pendientes { get; set; }

    /// <summary>Dirección confirma la orden antes de habilitar la dosis.</summary>
    public bool PuedeValidar { get; set; }

    public string? Error { get; set; }
}

public class OrdenMedicaFila
{
    public int Id { get; set; }

    public int EstudianteId { get; set; }

    public string Estudiante { get; set; } = string.Empty;

    public string? Curso { get; set; }

    public string Medicamento { get; set; } = string.Empty;

    public string Dosis { get; set; } = string.Empty;

    public string Frecuencia { get; set; } = string.Empty;

    public string? Horario { get; set; }

    public DateOnly VigenteDesde { get; set; }

    public DateOnly VigenteHasta { get; set; }

    public string Estado { get; set; } = string.Empty;

    public string? Medico { get; set; }

    public string? CargadaPor { get; set; }

    public string? ValidadaPor { get; set; }

    public int? DocumentoId { get; set; }

    public bool Vencida { get; set; }
}

/// <summary>Pantalla de carga de una orden médica por el TENS.</summary>
public class OrdenMedicaCargar
{
    public int EstudianteId { get; set; }

    public string Estudiante { get; set; } = string.Empty;

    public string? Curso { get; set; }

    public bool Habilitada { get; set; }

    /// <summary>Autorizaciones de medicación otorgadas que aún no tienen orden.</summary>
    public List<AutorizacionDisponible> Autorizaciones { get; set; } = new();

    public NuevaOrdenMedica Formulario { get; set; } = new();

    public string? Error { get; set; }
}

public class AutorizacionDisponible
{
    public int Id { get; set; }

    public string Texto { get; set; } = string.Empty;
}

/// <summary>Datos del formulario. Las fechas viajan como yyyy-MM-dd.</summary>
public class NuevaOrdenMedica
{
    public int AutorizacionId { get; set; }

    public string? Medicamento { get; set; }

    public decimal? DosisCantidad { get; set; }

    public string? DosisUnidad { get; set; }

    public string? Via { get; set; }

    public string? Frecuencia { get; set; }

    public string? Horario { get; set; }

    public string? Precauciones { get; set; }

    public string? MedicoNombre { get; set; }

    public string? VigenteDesde { get; set; }

    public string? VigenteHasta { get; set; }
}
