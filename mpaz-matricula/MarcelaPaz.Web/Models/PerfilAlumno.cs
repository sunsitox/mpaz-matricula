namespace MarcelaPaz.Web.Models;

/// <summary>
/// Ficha de consulta de un alumno: datos del registro único, historial de
/// matrículas, apoderados, contactos, retiros autorizados y salud declarada.
/// Sólo se muestran los vínculos y registros vigentes.
/// </summary>
public class PerfilAlumno
{
    /// <summary>Año escolar consultado: el activo o el elegido en el selector.</summary>
    public int Anio { get; set; }

    public int Id { get; set; }

    public string Nombre { get; set; } = string.Empty;

    /// <summary>RUN con puntos, como se muestra en pantalla.</summary>
    public string Rut { get; set; } = string.Empty;

    public DateOnly? FechaNacimiento { get; set; }

    public int? Edad { get; set; }

    public string? Nacionalidad { get; set; }

    public string? Domicilio { get; set; }

    public string? Comuna { get; set; }

    public bool? SaleSolo { get; set; }

    public bool? TieneSituacionMedica { get; set; }

    public string? NecesidadesAtencion { get; set; }

    /// <summary>Salida al baño durante la jornada (campo propio, MAT-05).</summary>
    public bool? SaleAlBano { get; set; }

    public List<MatriculaPerfil> Matriculas { get; set; } = new();

    public List<ApoderadoPerfil> Apoderados { get; set; } = new();

    /// <summary>Vínculos familiares ya cerrados, con la fecha en que terminaron (MAT-14).</summary>
    public List<ApoderadoPerfil> ApoderadosAnteriores { get; set; } = new();

    public List<ContactoPerfil> Contactos { get; set; } = new();

    public List<RetiroPerfil> Retiros { get; set; } = new();

    /// <summary>Notas de retiro registradas por UTP o Convivencia (pasos/17 y 24).</summary>
    public List<NotaRetiroPerfil> NotasRetiro { get; set; } = new();

    /// <summary>La sesión puede agregar notas de retiro.</summary>
    public bool PuedeNotaRetiro { get; set; }

    /// <summary>Observaciones de situación familiar (pasos/21, decisión 19).</summary>
    public List<ObservacionFamiliarPerfil> ObservacionesFamiliares { get; set; } = new();

    /// <summary>La sesión puede agregar observaciones familiares.</summary>
    public bool PuedeObservacionFamiliar { get; set; }

    /// <summary>La sesión puede ver observaciones familiares.</summary>
    public bool PuedeVerObservacionesFamiliares { get; set; }

    public List<SituacionPerfil> Situaciones { get; set; } = new();

    /// <summary>Restricciones vigentes que afectan a algún vínculo familiar.</summary>
    public List<string> Restricciones { get; set; } = new();

    public string? CursoActual { get; set; }

    public string? EstadoActual { get; set; }

    /// <summary>Folio y versión de la ficha vigente del año (MAT-08).</summary>
    public string? FolioFicha { get; set; }

    public short? VersionFicha { get; set; }

    public int? MatriculaId { get; set; }

    /// <summary>Última modificación del expediente y funcionario responsable.
    /// Viene del trigger de auditoría; sin historial muestra updated_at y
    /// quien creó la matrícula.</summary>
    public DateTimeOffset? ActualizadaEn { get; set; }

    public string? ActualizadaPor { get; set; }

    /// <summary>La matrícula tiene ficha generada y puede confirmarse (MAT-04).</summary>
    public bool PuedeConfirmar { get; set; }

    /// <summary>La matrícula está en un estado anulable (BORRADOR, FICHA_GENERADA o FIRMADA).</summary>
    public bool PuedeAnular { get; set; }

    /// <summary>La sesión puede validar institucionalmente (Dirección) y la
    /// matrícula está formalizada sin validar.</summary>
    public bool PuedeValidar { get; set; }

    /// <summary>Terminó 8º básico (último nivel del colegio) en un año anterior
    /// al consultado: egresado. Se toma del registro del egreso y, si aún no
    /// existe, se deriva de la última matrícula no anulada.</summary>
    public bool EsEgresado { get; set; }

    /// <summary>Registro formal del egreso de 8º básico vigente: año, fecha y
    /// funcionario que lo registró. Null si no se registró o fue anulado.</summary>
    public EgresoPerfil? Egreso { get; set; }

    /// <summary>Egresos anulados: se conservan como historial, del más reciente al más antiguo.</summary>
    public List<EgresoPerfil> EgresosAnulados { get; set; } = new();

    /// <summary>La sesión puede corregir el año o anular el egreso.</summary>
    public bool PuedeEditarEgreso { get; set; }

    /// <summary>La sesión puede registrar el egreso del alumno (área EGRESO).</summary>
    public bool PuedeRegistrarEgreso { get; set; }

    /// <summary>La sesión puede emitir la constancia del egreso vigente.</summary>
    public bool PuedeEmitirConstancia { get; set; }

    /// <summary>La sesión puede consultar y descargar las constancias emitidas.</summary>
    public bool PuedeVerConstancias { get; set; }

    /// <summary>Constancias de egreso emitidas, la más reciente primero.</summary>
    public List<ConstanciaPerfil> Constancias { get; set; } = new();

    /// <summary>Fecha y responsable de la validación institucional (MAT-12).</summary>
    public DateTimeOffset? ValidadaEn { get; set; }

    public string? ValidadaPor { get; set; }

    /// <summary>Hay ficha vigente y la sesión puede validar la documentación
    /// (Dirección, área DOCUMENTOS · MAT-10).</summary>
    public bool PuedeValidarDocumentacion { get; set; }

    /// <summary>Dónde queda el original en papel de la ficha vigente (MAT-10).</summary>
    public string? UbicacionOriginalFisico { get; set; }

    /// <summary>PENDIENTE, VALIDADA u OBSERVADA (MAT-10).</summary>
    public string EstadoValidacion { get; set; } = "PENDIENTE";

    public string? ValidacionDocumentalPor { get; set; }

    public DateTimeOffset? ValidacionDocumentalEn { get; set; }

    public string? ObservacionValidacion { get; set; }

    /// <summary>Autorizaciones del apoderado con su estado e historial (MAT-04).</summary>
    public List<AutorizacionPerfil> Autorizaciones { get; set; } = new();

    /// <summary>Versiones de la ficha de la matrícula consultada (MAT-14).</summary>
    public List<VersionPerfil> Versiones { get; set; } = new();

    /// <summary>PIE y apoyos declarados (MAT-03).</summary>
    public string? PieParticipa { get; set; }

    public bool? PieDiagnostico { get; set; }

    public string? PieApoyos { get; set; }

    /// <summary>Requisitos documentales de la matrícula del año (MAT-06/07/09).</summary>
    public List<DocumentoPerfil> Documentos { get; set; } = new();

    // Qué bloques puede ver esta sesión. El servidor no consulta ni proyecta los
    // datos de un área sin su permiso; la vista usa estas banderas para explicar
    // la ausencia en lugar de mostrar una lista vacía (S-02).
    public bool PuedeVerFamilia { get; set; }

    public bool PuedeVerRetiro { get; set; }

    public bool PuedeVerSalud { get; set; }

    public bool PuedeVerPie { get; set; }

    public bool PuedeVerAutorizaciones { get; set; }

    public bool PuedeEditarAutorizaciones { get; set; }

    /// <summary>Hay una ficha vigente y la sesión puede generar versiones (MAT-18).</summary>
    public bool PuedeCorregirFicha { get; set; }

    /// <summary>El año consultado no tiene matrícula y la sesión puede crearla (MAT-01).</summary>
    public bool PuedeAbrirMatricula { get; set; }

    public bool PuedeVerMedicacion { get; set; }

    public bool PuedeRegistrarDosis { get; set; }

    public List<PrescripcionPerfil> Prescripciones { get; set; } = new();

    public List<DosisPerfil> UltimasDosis { get; set; } = new();

    public bool PuedeVerDocumentos { get; set; }

    public bool PuedeSubirDocumentos { get; set; }

    /// <summary>La matrícula del año está apta para certificar alumno regular
    /// (firmada, confirmada o validada). Habilita el botón de emisión.</summary>
    public bool PuedeEmitirCertificado { get; set; }

    /// <summary>Fecha de firma de la ficha vigente (MAT-10): requisito para VALIDADA.</summary>
    public DateOnly? FechaFirmaFicha { get; set; }

    /// <summary>Escaneo vigente de la ficha firmada (MAT-09), si existe.</summary>
    public int? FichaFirmadaDocumentoId { get; set; }

    public string? FichaFirmadaNombre { get; set; }

    public DateTimeOffset? FichaFirmadaSubidaEn { get; set; }

    public class MatriculaPerfil
    {
        public short Anio { get; set; }

        public string? Curso { get; set; }

        public string Estado { get; set; } = string.Empty;

        public string Tipo { get; set; } = string.Empty;
    }

    public class ApoderadoPerfil
    {
        public string Nombre { get; set; } = string.Empty;

        public string Rut { get; set; } = string.Empty;

        public string Vinculo { get; set; } = string.Empty;

        public string? Telefono { get; set; }

        public string? Correo { get; set; }

        public bool TieneRestriccion { get; set; }

        /// <summary>Fin del vínculo, cuando ya no está vigente.</summary>
        public DateOnly? Hasta { get; set; }
    }

    public class ConstanciaPerfil
    {
        public int Id { get; set; }

        public string Folio { get; set; } = string.Empty;

        public DateTimeOffset EmitidaEn { get; set; }

        /// <summary>Se emitió antes de que Dirección aprobara el texto y la firma.</summary>
        public bool Provisional { get; set; }
    }

    public class EgresoPerfil
    {
        /// <summary>Año escolar en que terminó 8º básico.</summary>
        public int Anio { get; set; }

        public DateTimeOffset RegistradoEn { get; set; }

        /// <summary>Nombre del funcionario que registró el egreso.</summary>
        public string? RegistradoPor { get; set; }

        public DateTimeOffset? AnuladoEn { get; set; }

        public string? AnuladoPor { get; set; }

        public string? MotivoAnulacion { get; set; }

        public DateTimeOffset? CorregidoEn { get; set; }

        public string? CorregidoPor { get; set; }

        public string? MotivoCorreccion { get; set; }
    }

    public class AutorizacionPerfil
    {
        public int Id { get; set; }

        public string Tipo { get; set; } = string.Empty;

        public string Etiqueta { get; set; } = string.Empty;

        /// <summary>PENDIENTE, OTORGADA, RECHAZADA, REVOCADA, VENCIDA o REEMPLAZADA.</summary>
        public string Estado { get; set; } = "PENDIENTE";

        public string EstadoEtiqueta { get; set; } = "Pendiente";

        public DateOnly? FechaFirma { get; set; }

        public DateOnly? VigenteDesde { get; set; }

        public DateOnly? VigenteHasta { get; set; }

        public DateTimeOffset? RevocadaEn { get; set; }

        public string? MotivoRevocacion { get; set; }

        public List<string> Alcances { get; set; } = new();
    }

    public class VersionPerfil
    {
        public int Id { get; set; }

        public short Numero { get; set; }

        public string Folio { get; set; } = string.Empty;

        public string Estado { get; set; } = string.Empty;

        public DateTimeOffset GeneradaEn { get; set; }

        public string? GeneradaPor { get; set; }

        public string? MotivoCorreccion { get; set; }
    }

    public class ContactoPerfil
    {
        public string Nombre { get; set; } = string.Empty;

        public string Telefono { get; set; } = string.Empty;

        public string Vinculo { get; set; } = string.Empty;
    }

    public class RetiroPerfil
    {
        public string Nombre { get; set; } = string.Empty;

        public string Rut { get; set; } = string.Empty;

        public string Vinculo { get; set; } = string.Empty;
    }

    public class NotaRetiroPerfil
    {
        public int Id { get; set; }

        public string Tipo { get; set; } = string.Empty;

        public string Etiqueta { get; set; } = string.Empty;

        public string Detalle { get; set; } = string.Empty;

        public DateOnly? VigenteDesde { get; set; }

        public DateOnly? VigenteHasta { get; set; }

        /// <summary>Nombre del funcionario que la registró (UTP/Convivencia).</summary>
        public string? RegistradoPorNombre { get; set; }

        public DateTimeOffset RegistradoEn { get; set; }

        /// <summary>Rige hoy: desde ya comenzó y aún no venció.</summary>
        public bool EsVigente { get; set; }
    }

    public class ObservacionFamiliarPerfil
    {
        public string Detalle { get; set; } = string.Empty;

        public DateOnly? VigenteDesde { get; set; }

        public DateOnly? VigenteHasta { get; set; }

        public DateTimeOffset RegistradoEn { get; set; }
    }

    public class SituacionPerfil
    {
        public string Tipo { get; set; } = string.Empty;

        public string Descripcion { get; set; } = string.Empty;

        public bool? EnTratamiento { get; set; }
    }

    public class PrescripcionPerfil
    {
        public int Id { get; set; }

        public string Medicamento { get; set; } = string.Empty;

        public string Dosis { get; set; } = string.Empty;

        public string Frecuencia { get; set; } = string.Empty;

        /// <summary>Hora o horas indicadas en la orden médica (p. ej. 08:00 y 14:00).</summary>
        public string? Horario { get; set; }

        public DateOnly VigenteHasta { get; set; }

        public string Estado { get; set; } = string.Empty;
    }

    public class DosisPerfil
    {
        public string Medicamento { get; set; } = string.Empty;

        public DateTimeOffset AdministradoEn { get; set; }

        public string Dosis { get; set; } = string.Empty;

        public string? Tens { get; set; }
    }

    public class DocumentoPerfil
    {
        public int RequisitoId { get; set; }

        public string Tipo { get; set; } = string.Empty;

        public string Etiqueta { get; set; } = string.Empty;

        public string Estado { get; set; } = "PENDIENTE";

        public int? DocumentoId { get; set; }

        public string? NombreArchivo { get; set; }

        public DateTimeOffset? SubidoEn { get; set; }

        /// <summary>GENERAL, SALUD, PIE o JUDICIAL.</summary>
        public string Sensibilidad { get; set; } = "GENERAL";

        public string? Observacion { get; set; }
    }
}
