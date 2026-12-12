using MarcelaPaz.Web.Servicios;

namespace MarcelaPaz.Web.Models;

/// <summary>
/// Panel de Enfermería: lista de estudiantes y ficha de atención.
/// El panel muestra sólo lo necesario para atender (identidad, curso,
/// salud vigente y contacto de emergencia): no es la ficha del estudiante.
/// </summary>
public class TensPanel
{
    public string? Busqueda { get; set; }

    public string? Curso { get; set; }

    /// <summary>Filtro de triage: todos, alerta, medicacion, hoy.</summary>
    public string? Alerta { get; set; }

    /// <summary>Orden de la tabla: prioridad, nombre/curso/senales/hoy asc/desc.</summary>
    public string Orden { get; set; } = "prioridad";

    public List<string> Cursos { get; set; } = new();

    /// <summary>Sólo la página actual del panel, no el padrón completo.</summary>
    public List<EstudianteItem> Estudiantes { get; set; } = new();

    /// <summary>Total de estudiantes que pasan los filtros, sin paginar.</summary>
    public int TotalEstudiantes { get; set; }

    /// <summary>Página actual, desde 1.</summary>
    public int Pagina { get; set; } = 1;

    /// <summary>Estudiantes por página del panel.</summary>
    public const int TamanoPagina = 50;

    public int TotalPaginas => Math.Max(1, (int)Math.Ceiling(TotalEstudiantes / (double)TamanoPagina));

    public bool HayAnterior => Pagina > 1;

    public bool HaySiguiente => Pagina < TotalPaginas;

    /// <summary>Primer estudiante visible de la página (0 si no hay resultados).</summary>
    public int Desde => TotalEstudiantes == 0 ? 0 : (Pagina - 1) * TamanoPagina + 1;

    /// <summary>Último estudiante visible de la página (0 si no hay resultados).</summary>
    public int Hasta => Math.Min(Pagina * TamanoPagina, TotalEstudiantes);

    public class EstudianteItem
    {
        public int Id { get; set; }

        public string Nombre { get; set; } = string.Empty;

        public string? Curso { get; set; }

        /// <summary>Tiene al menos una prescripción VIGENTE.</summary>
        public bool ConPrescripcionVigente { get; set; }

        /// <summary>Tiene al menos una alergia vigente declarada en matrícula.</summary>
        public bool TieneAlergia { get; set; }

        /// <summary>Tiene alguna situación médica vigente o antecedente marcado.</summary>
        public bool TieneSituacionMedica { get; set; }

        /// <summary>Atenciones registradas hoy.</summary>
        public int AtencionesHoy { get; set; }
    }
}

/// <summary>
/// Ficha de atención de un estudiante: datos mínimos, salud vigente,
/// a quién llamar en emergencia, historial y formularios de registro.
/// </summary>
public class TensAtencion
{
    public int EstudianteId { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public string? Curso { get; set; }

    /// <summary>Situaciones médicas vigentes (alergias, crónicos, etc.).</summary>
    public List<string> Situaciones { get; set; } = new();

    /// <summary>Solo las de tipo ALERGIA, destacadas arriba.</summary>
    public List<string> Alergias { get; set; } = new();

    public bool? TieneSituacionMedica { get; set; }

    /// <summary>Necesidades de atención declaradas en la matrícula.</summary>
    public string? NecesidadesAtencion { get; set; }

    public bool? SaleAlBano { get; set; }

    /// <summary>Contacto sanitario declarado en la ficha (nombre + teléfono).</summary>
    public string? ContactoSanitario { get; set; }

    /// <summary>A quién llamar si ocurre algo: contactos vigentes en orden.</summary>
    public List<ContactoItem> ContactosEmergencia { get; set; } = new();

    public List<PrescripcionItem> PrescripcionesVigentes { get; set; } = new();

    public List<HistorialItem> Historial { get; set; } = new();

    public bool PuedeRegistrar { get; set; }

    public class ContactoItem
    {
        public string Nombre { get; set; } = string.Empty;

        public string Telefono { get; set; } = string.Empty;

        public string Vinculo { get; set; } = string.Empty;
    }

    public class PrescripcionItem
    {
        public int Id { get; set; }

        public string Medicamento { get; set; } = string.Empty;

        public string Dosis { get; set; } = string.Empty;

        public string Frecuencia { get; set; } = string.Empty;

        public string? Horario { get; set; }
    }

    public class HistorialItem
    {
        public int? AtencionEditableId { get; set; }

        public bool Corregida { get; set; }

        /// <summary>Instante del registro, en UTC como se guarda en la base.</summary>
        public DateTimeOffset Cuando { get; set; }

        /// <summary>Fecha y hora de Chile, en formato dd-MM-yyyy HH:mm.</summary>
        public string CuandoTexto => HoraChile.AHoraLocal(Cuando).ToString("dd-MM-yyyy HH:mm");

        /// <summary>¿Se registró hoy, en hora de Chile?</summary>
        public bool EsHoy => HoraChile.EsHoy(Cuando);

        /// <summary>ATENCION o DOSIS.</summary>
        public string Tipo { get; set; } = string.Empty;

        /// <summary>Atención: por qué llegó. Dosis: medicamento.</summary>
        public string Motivo { get; set; } = string.Empty;

        /// <summary>Atención: tratamiento aplicado. Dosis: cantidad e incidencias.</summary>
        public string Detalle { get; set; } = string.Empty;

        public string? RegistradoPor { get; set; }
    }
}
