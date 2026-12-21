using MarcelaPaz.Domain.Entidades;
using MarcelaPaz.Domain.Identificacion;
using MarcelaPaz.Infrastructure.Persistence;
using MarcelaPaz.Web.Models;
using MarcelaPaz.Web.Seguridad;
using MarcelaPaz.Web.Servicios;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MarcelaPaz.Web.Controllers;

/// <summary>
/// Registro de alumnos: listado con búsqueda y filtros, y la ficha de consulta
/// de cada estudiante con sus documentos, salud, retiros, autorizaciones y egreso.
/// </summary>
[Authorize(Policy = PermisoPolicyProvider.Prefijo + "GENERAL:LEER")]
public class AlumnosController : Controller
{
    private readonly MatriculaDbContext _db;
    private readonly RegistroFicha _registro;
    private readonly IAuditoriaAcceso _auditoria;
    private readonly AnioEscolar _anios;
    private readonly EscrituraAuditada _escritura;
    private readonly ExpedienteDocumentos _documentos;
    private readonly EliminarEstudiante _eliminar;
    private readonly IConfiguration _configuracion;

    public AlumnosController(
        MatriculaDbContext db,
        RegistroFicha registro,
        IAuditoriaAcceso auditoria,
        AnioEscolar anios,
        EscrituraAuditada escritura,
        ExpedienteDocumentos documentos,
        EliminarEstudiante eliminar,
        IConfiguration configuracion)
    {
        _db = db;
        _registro = registro;
        _auditoria = auditoria;
        _anios = anios;
        _escritura = escritura;
        _documentos = documentos;
        _eliminar = eliminar;
        _configuracion = configuracion;
    }

    /// <summary>¿La sesión tiene el permiso de área indicado?</summary>
    private bool Puede(string area) => User.HasClaim("permiso", $"{area}:LEER");

    /// <summary>Datos del egreso para la ficha, con el nombre de cada responsable.</summary>
    private static PerfilAlumno.EgresoPerfil EgresoPerfil(
        EgresoEstudiante egreso, IReadOnlyDictionary<int, string> nombres) =>
        new()
        {
            Anio = egreso.Anio,
            RegistradoEn = egreso.RegistradoEn,
            RegistradoPor = nombres.GetValueOrDefault(egreso.RegistradoPor),
            AnuladoEn = egreso.AnuladoEn,
            AnuladoPor = egreso.AnuladoPor is int anuladoPor
                ? nombres.GetValueOrDefault(anuladoPor)
                : null,
            MotivoAnulacion = egreso.MotivoAnulacion,
            CorregidoEn = egreso.CorregidoEn,
            CorregidoPor = egreso.CorregidoPor is int corregidoPor
                ? nombres.GetValueOrDefault(corregidoPor)
                : null,
            MotivoCorreccion = egreso.MotivoCorreccion,
        };

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? curso, string? estado, string? orden, string? dir, int? anio, bool pendientes = false, int pagina = 1, int tamano = 50)
    {
        var anios = await _anios.ListarAsync();
        var anioConsulta = await _anios.ResolverAsync(anio);

        if (anioConsulta is null)
        {
            TempData["Aviso"] =
                "No hay un año escolar con matrícula activa. Secretaría o Dirección debe definirlo en Configuración → Año escolar.";

            return View(new FiltroAlumnos { Anios = anios.Select(opcion => opcion.Anio).ToList() });
        }

        var estudiantes = await _db.Estudiantes
            .AsNoTracking()
            .Include(e => e.Comuna)
            .OrderBy(e => e.ApellidoPaterno)
            .ThenBy(e => e.Nombres)
            .ToListAsync();

        var matriculas = await _db.Matriculas
            .AsNoTracking()
            .Where(m => m.Anio == anioConsulta)
            .Select(m => new
            {
                m.Id,
                m.EstudianteId,
                m.Estado,
                m.Tipo,
                Curso = m.Curso != null ? m.Curso.Nombre : null,
            })
            .ToListAsync();

        var delAnio = matriculas
            .GroupBy(m => m.EstudianteId)
            .ToDictionary(grupo => grupo.Key, grupo => grupo.First());

        // Egresados: alumnos con un egreso vigente. Sólo cambia el estado de
        // quien no tiene matrícula del año; el egreso no reemplaza una matrícula.
        var idsEgresados = (await _db.EgresosEstudiante
                .AsNoTracking()
                .Where(e => e.AnuladoEn == null)
                .Select(e => e.EstudianteId)
                .ToListAsync())
            .ToHashSet();

        // MAT-11: se marca como pendiente la matrícula sin ficha vigente o con
        // requisitos documentales todavía en PENDIENTE. Las dos consultas se
        // hacen en bloque para no repetir una por alumno.
        var idsMatriculas = delAnio.Values.Select(m => m.Id).ToList();

        var conFicha = idsMatriculas.Count == 0
            ? new HashSet<int>()
            : (await _db.FichaVersiones
                .AsNoTracking()
                .Where(v => idsMatriculas.Contains(v.MatriculaId) && v.Estado == "VIGENTE")
                .Select(v => v.MatriculaId)
                .Distinct()
                .ToListAsync())
            .ToHashSet();

        var documentosPendientes = idsMatriculas.Count == 0
            ? new Dictionary<int, int>()
            : await _db.RequisitosDocumentales
                .AsNoTracking()
                .Where(r => idsMatriculas.Contains(r.MatriculaId) && r.Estado == "PENDIENTE")
                .GroupBy(r => r.MatriculaId)
                .Select(grupo => new { MatriculaId = grupo.Key, Total = grupo.Count() })
                .ToDictionaryAsync(fila => fila.MatriculaId, fila => fila.Total);

        var todos = estudiantes
            .Select(estudiante =>
            {
                delAnio.TryGetValue(estudiante.Id, out var matricula);

                var documentos = matricula is null ? 0 : documentosPendientes.GetValueOrDefault(matricula.Id);

                return new AlumnoListado
                {
                    Id = estudiante.Id,
                    Nombre = estudiante.NombreCompleto,
                    TipoIdentificador = estudiante.TipoIdentificador,
                    Identificador = estudiante.Identificador,
                    // Sólo el RUN se formatea: un IPE no tiene dígito verificador.
                    Rut = string.Equals(estudiante.TipoIdentificador, "RUN", StringComparison.OrdinalIgnoreCase)
                        ? RutChileno.Formatear(estudiante.Identificador)
                        : estudiante.Identificador.ToUpperInvariant(),
                    Curso = matricula?.Curso,
                    Estado = matricula?.Estado,
                    Tipo = matricula?.Tipo,
                    Comuna = estudiante.Comuna?.Nombre,
                    SinFicha = matricula is not null && !conFicha.Contains(matricula.Id),
                    DocumentosPendientes = documentos,
                    EsEgresado = matricula is null && idsEgresados.Contains(estudiante.Id),
                };
            })
            .ToList();

        // Sólo se aceptan las columnas conocidas; cualquier otra vuelve a nombre.
        var columnas = new[] { "nombre", "rut", "curso", "estado", "tipo", "comuna", "pendientes" };
        var ordenPedido = (orden ?? string.Empty).ToLowerInvariant();
        var ordenValido = columnas.Contains(ordenPedido) ? ordenPedido : "nombre";
        var descendente = string.Equals(dir, "desc", StringComparison.OrdinalIgnoreCase);

        var filtro = new FiltroAlumnos
        {
            Anio = anioConsulta.Value,
            Anios = anios.Select(opcion => opcion.Anio).ToList(),
            Texto = q?.Trim(),
            Curso = string.IsNullOrWhiteSpace(curso) ? null : curso,
            Estado = string.IsNullOrWhiteSpace(estado) ? null : estado,
            SoloPendientes = pendientes,
            Orden = ordenValido,
            Direccion = descendente ? "desc" : "asc",
            Cursos = todos
                .Where(a => !string.IsNullOrWhiteSpace(a.Curso))
                .Select(a => a.Curso!)
                .Distinct()
                .OrderBy(nombre => nombre, StringComparer.CurrentCulture)
                .ToList(),
            // Estados de matrícula, «Egresado» y «Sin matrícula», cada uno sólo
            // si hay alumnos que lo cumplen.
            Estados = EstadosListado.Opciones(todos),
        };

        var filas = todos.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            // Sin tildes y en mayúsculas: «gonzalez» encuentra «González».
            var texto = SinTildes(filtro.Texto).ToUpperInvariant();
            var soloDocumento = filtro.Texto
                .Replace(".", string.Empty)
                .Replace("-", string.Empty)
                .Replace(" ", string.Empty)
                .ToUpperInvariant();

            filas = filas.Where(a =>
                SinTildes(a.Nombre).ToUpperInvariant().Contains(texto, StringComparison.Ordinal)
                || a.Identificador
                    .Replace(".", string.Empty)
                    .Replace("-", string.Empty)
                    .Replace(" ", string.Empty)
                    .StartsWith(soloDocumento, StringComparison.OrdinalIgnoreCase));
        }

        if (filtro.Curso is not null)
        {
            filas = filas.Where(a => a.Curso == filtro.Curso);
        }

        filas = EstadosListado.Filtrar(filas, filtro.Estado);

        if (filtro.SoloPendientes)
        {
            filas = filas.Where(a => a.TienePendientes);
        }

        var ordenadas = Ordenar(filas, filtro.Orden, filtro.Direccion == "desc").ToList();

        // Paginación: sólo se renderiza una página del padrón (25/50/100).
        var tamanoPagina = tamano switch { 25 => 25, 100 => 100, _ => 50 };
        var totalAlumnos = ordenadas.Count;
        var totalPaginas = Math.Max(1, (int)Math.Ceiling(totalAlumnos / (double)tamanoPagina));
        var paginaActual = Math.Min(Math.Max(pagina, 1), totalPaginas);

        filtro.TamanoPagina = tamanoPagina;
        filtro.TotalAlumnos = totalAlumnos;
        filtro.Pagina = paginaActual;
        filtro.Alumnos = ordenadas
            .Skip((paginaActual - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .ToList();

        // MAT-13: una búsqueda permite barrer el padrón. Se registra el término
        // en hash (no el RUN consultado) junto con el número de resultados.
        if (!string.IsNullOrWhiteSpace(q))
        {
            var huella = Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes(q.Trim().ToUpperInvariant())))[..12];

            await _auditoria.RegistrarAsync(
                "BUSCAR",
                "GENERAL",
                "alumnos_busqueda",
                detalle: $"{{\"termino\":\"{huella}\",\"resultados\":{filtro.TotalAlumnos}}}");
        }

        return View(filtro);
    }

    /// <summary>Ficha de consulta del alumno: matrículas, apoderados, retiros y salud.</summary>
    [HttpGet]
    public async Task<IActionResult> Detalle(int id, int? anio)
    {
        var anioConsulta = await _anios.ResolverAsync(anio);

        if (anioConsulta is null)
        {
            TempData["Aviso"] =
                "No hay un año escolar con matrícula activa. Secretaría o Dirección debe definirlo en Configuración → Año escolar.";

            return RedirectToAction(nameof(Index));
        }

        var estudiante = await _db.Estudiantes
            .AsNoTracking()
            .Include(e => e.Comuna)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (estudiante is null)
        {
            return NotFound();
        }

        var matriculas = await _db.Matriculas
            .AsNoTracking()
            .Include(m => m.Curso)
            .Where(m => m.EstudianteId == id)
            .OrderByDescending(m => m.Anio)
            .ToListAsync();

        // Permisos por área (S-02): la consulta de alumnos se abre con
        // GENERAL:LEER, pero cada bloque sensible exige su propio permiso y, si
        // falta, ni se consulta ni se proyecta.
        var puedeFamilia = Puede("FAMILIA");
        var puedeRetiro = Puede("RETIRO");
        // UTP y Convivencia registran las notas de retiro (pasos/17 y 24);
        // Secretaría e Inspectoría sólo las leen.
        var puedeNotaRetiro = User.HasClaim("permiso", "RETIRO:EDITAR")
            || User.HasClaim("permiso", "RETIRO:CREAR");
        // Observaciones de situación familiar (pasos/21): área propia. UTP y
        // Convivencia escriben; Dirección solo lee. Sin el permiso ni se
        // consultan.
        // Solo UTP, Convivencia, PIE e Inspectoría ven las observaciones de
        // situación familiar; los demás roles ni siquiera las consultan.
        var puedeVerObservaciones = User.PuedeVerObservacionesFamiliares();
        var puedeObservacionFamiliar = User.HasClaim("permiso", "SITUACION_FAMILIAR:CREAR")
            || User.HasClaim("permiso", "SITUACION_FAMILIAR:EDITAR");
        var esInspectoria = User.IsInRole("INSPECTORIA");
        var puedeSalud = !esInspectoria && Puede("SALUD");
        var puedePie = !esInspectoria && Puede("PIE");
        var puedeAutorizaciones = Puede("AUTORIZACIONES");
        var puedeDocumentos = Puede("DOCUMENTOS");
        var puedeSubirDocumentos = User.HasClaim("permiso", "DOCUMENTOS:CREAR");
        var puedeEditarAutorizaciones = User.HasClaim("permiso", "AUTORIZACIONES:EDITAR");
        var puedeValidarDocumentacion = User.HasClaim("permiso", "DOCUMENTOS:VALIDAR");
        var puedeCrearMatricula = User.HasClaim("permiso", "GENERAL:CREAR");
        // MAT-05 depende del protocolo TENS: aunque la matriz conceda el
        // permiso, la medicación queda apagada hasta que el colegio lo apruebe.
        var medicacionHabilitada = _configuracion.GetValue("Medicacion:Habilitada", false);
        var puedeMedicacion = medicacionHabilitada && Puede("MEDICACION");
        var puedeRegistrarDosis = medicacionHabilitada && User.HasClaim("permiso", "MEDICACION:CREAR");
        // INSPECTORIA edita datos del estudiante sin generar matrículas (Johan 17-11-2026).
        var puedeEditarMatricula = puedeCrearMatricula || User.HasClaim("permiso", "GENERAL:EDITAR");
        var hoy = DateOnly.FromDateTime(DateTime.Today);

        // MAT-03 / MAT-14: se leen también los vínculos cerrados, para mostrar los
        // cambios de apoderado sin perder el historial.
        var vinculosTodos = puedeFamilia
            ? await _db.EstudiantesPersonas
                .AsNoTracking()
                .Include(v => v.Persona)
                .Where(v => v.EstudianteId == id)
                .OrderBy(v => v.Id)
                .ToListAsync()
            : new List<EstudiantePersona>();

        var vinculos = vinculosTodos.Where(v => v.VigenteHasta == null).ToList();
        var vinculosAnteriores = vinculosTodos
            .Where(v => v.VigenteHasta is not null)
            .OrderByDescending(v => v.VigenteHasta)
            .ThenBy(v => v.Id)
            .ToList();

        var idsVinculos = vinculos.Select(v => v.Id).ToList();

        var restricciones = puedeFamilia
            ? await _db.RestriccionesFamiliares
                .AsNoTracking()
                .Where(r => idsVinculos.Contains(r.EstudiantePersonaId) && r.VigenteHasta == null)
                .ToListAsync()
            : new List<RestriccionFamiliar>();

        var contactos = puedeFamilia
            ? await _db.ContactosEmergencia
                .AsNoTracking()
                .Where(c => c.EstudianteId == id && c.VigenteHasta == null)
                .OrderBy(c => c.Orden)
                .ToListAsync()
            : new List<ContactoEmergencia>();

        var retiros = puedeRetiro
            ? await _db.RetirosAutorizados
                .AsNoTracking()
                .Where(r => r.EstudianteId == id && r.VigenteHasta == null)
                .OrderBy(r => r.Id)
                .ToListAsync()
            : new List<RetiroAutorizado>();

        var notasRetiro = puedeRetiro
            ? await _db.NotasRetiro
                .AsNoTracking()
                .Where(n => n.EstudianteId == id)
                .OrderByDescending(n => n.RegistradoEn)
                .ThenByDescending(n => n.Id)
                .Take(50)
                .ToListAsync()
            : new List<NotaRetiro>();

        var observacionesFamiliares = puedeVerObservaciones
            ? await _db.ObservacionesFamiliares
                .AsNoTracking()
                .Where(o => o.EstudianteId == id)
                .OrderByDescending(o => o.RegistradoEn)
                .ThenByDescending(o => o.Id)
                .Take(50)
                .ToListAsync()
            : new List<ObservacionSituacionFamiliar>();

        var salud = puedeSalud
            ? await _db.AntecedentesSalud
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.EstudianteId == id)
            : null;

        var apoyo = puedePie
            ? await _db.AntecedentesApoyo
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.EstudianteId == id)
            : null;

        var situaciones = puedeSalud
            ? await _db.SituacionesMedicas
                .AsNoTracking()
                .Where(s => s.EstudianteId == id && s.VigenteHasta == null)
                .OrderBy(s => s.Id)
                .ToListAsync()
            : new List<SituacionMedica>();

        var vigente = matriculas.FirstOrDefault(m => m.Anio == anioConsulta);

        // Egreso de 8º básico: el registro formal fija el año, la fecha y quien
        // lo registró. Si aún no se registró, se deriva de la última matrícula
        // no anulada (último nivel del colegio y sin matrícula del año).
        var egresos = await _db.EgresosEstudiante
            .AsNoTracking()
            .Where(e => e.EstudianteId == id)
            .OrderByDescending(e => e.RegistradoEn)
            .ThenByDescending(e => e.Id)
            .ToListAsync();

        // Un solo egreso vigente; los anulados se conservan como historial.
        var egreso = egresos.FirstOrDefault(e => e.AnuladoEn is null);

        var idsFuncionariosEgreso = egresos
            .SelectMany(e => new[] { e.RegistradoPor, e.AnuladoPor, e.CorregidoPor })
            .Where(funcionario => funcionario is not null)
            .Select(funcionario => funcionario!.Value)
            .Distinct()
            .ToList();

        var nombresEgreso = idsFuncionariosEgreso.Count == 0
            ? new Dictionary<int, string>()
            : await _db.Funcionarios
                .AsNoTracking()
                .Where(f => idsFuncionariosEgreso.Contains(f.Id))
                .ToDictionaryAsync(f => f.Id, f => f.Nombre);

        // Constancias de egreso emitidas: se pueden volver a descargar mientras
        // el egreso siga vigente.
        var constancias = await _db.ConstanciasEgreso
            .AsNoTracking()
            .Where(c => c.EstudianteId == id && c.AnuladoEn == null)
            .OrderByDescending(c => c.Id)
            .Take(10)
            .ToListAsync();

        var ultimaNoAnulada = matriculas.FirstOrDefault(m => m.Estado != "ANULADA");

        var ultimoCursoEsOctavo = ultimaNoAnulada is not null
            && NivelesCurso.EsUltimo(NivelesCurso.DesdeNombre(ultimaNoAnulada.Curso?.Nombre));

        // Si hay registro, manda el registro: vigente es egresado y anulado no lo
        // es, aunque la última matrícula sea de 8º. Sin registro se deriva.
        var esEgresado = egresos.Count > 0
            ? egreso is not null
            : ultimoCursoEsOctavo && ultimaNoAnulada!.Anio < anioConsulta.Value;

        // Registrar el egreso sin pasar por «Renovar»: el alumno ya terminó 8º en
        // un año anterior y no tiene un egreso vigente.
        var anioActivo = await _anios.ActivoAsync();

        var puedeRegistrarEgreso = User.HasClaim("permiso", "EGRESO:CREAR")
            && egreso is null
            && ultimoCursoEsOctavo
            && ultimaNoAnulada!.Anio <= (anioActivo ?? anioConsulta.Value);

        var ficha = vigente is null
            ? null
            : await _db.FichaVersiones
                .AsNoTracking()
                .Where(v => v.MatriculaId == vigente.Id && v.Estado == "VIGENTE")
                .OrderByDescending(v => v.NumeroVersion)
                .FirstOrDefaultAsync();

        // MAT-14: historial completo de versiones de la matrícula consultada.
        var versiones = vigente is null
            ? new List<FichaVersion>()
            : await _db.FichaVersiones
                .AsNoTracking()
                .Where(v => v.MatriculaId == vigente.Id)
                .OrderByDescending(v => v.NumeroVersion)
                .ToListAsync();

        var idsGeneradores = versiones.Select(v => v.GeneradaPor).Distinct().ToList();

        var nombresFuncionarios = idsGeneradores.Count == 0
            ? new Dictionary<int, string>()
            : await _db.Funcionarios
                .AsNoTracking()
                .Where(f => idsGeneradores.Contains(f.Id))
                .ToDictionaryAsync(f => f.Id, f => f.Nombre);

        // Última actualización del expediente: la escribe el trigger de
        // auditoría en cada cambio de la matrícula, con el funcionario de la
        // sesión. Sin historial se muestra updated_at y quien la creó.
        var ultimoCambio = vigente is null
            ? null
            : await _db.HistorialCambios
                .AsNoTracking()
                .Where(h => h.Tabla == "matricula_anual" && h.RegistroId == vigente.Id)
                .OrderByDescending(h => h.CambiadoEn)
                .FirstOrDefaultAsync();

        var idsResponsables = new List<int>();

        if (vigente?.CreadaPor is int creadaPor)
        {
            idsResponsables.Add(creadaPor);
        }

        if (vigente?.ConfirmadaPor is int confirmadaPor)
        {
            idsResponsables.Add(confirmadaPor);
        }

        if (vigente?.ValidadaPor is int validadaPor)
        {
            idsResponsables.Add(validadaPor);
        }

        // MAT-10: quien validó la documentación de la ficha vigente también se
        // muestra como responsable en la ficha del alumno.
        if (ficha?.ValidadoPor is int validadorDocumental)
        {
            idsResponsables.Add(validadorDocumental);
        }

        if (ultimoCambio?.FuncionarioId is int responsableId)
        {
            idsResponsables.Add(responsableId);
        }

        var nombresResponsables = idsResponsables.Count == 0
            ? new Dictionary<int, string>()
            : await _db.Funcionarios
                .AsNoTracking()
                .Where(f => idsResponsables.Contains(f.Id))
                .ToDictionaryAsync(f => f.Id, f => f.Nombre);

        // MAT-04: el vencimiento se calcula al leer (EstadoEfectivo) y lo
        // persiste la revisión programada; este GET no modifica la base.

        // MAT-04 / MAT-14: se listan todas las autorizaciones, no sólo las
        // vigentes, para conservar el historial de respuestas y revocaciones.
        var autorizaciones = puedeAutorizaciones
            ? await _db.Autorizaciones
                .AsNoTracking()
                .Where(a => a.EstudianteId == id)
                .OrderBy(a => a.Tipo)
                .ThenByDescending(a => a.VigenteDesde)
                .ThenByDescending(a => a.Id)
                .ToListAsync()
            : new List<Autorizacion>();

        var idsAutorizaciones = autorizaciones.Select(a => a.Id).ToList();

        var alcances = idsAutorizaciones.Count == 0
            ? new List<AutorizacionAlcance>()
            : await _db.AutorizacionesAlcance
                .AsNoTracking()
                .Where(a => idsAutorizaciones.Contains(a.AutorizacionId))
                .ToListAsync();

        // MAT-06/07/09: requisitos de la matrícula del año. Sin DOCUMENTOS:LEER no
        // se consultan ni se proyectan.
        var requisitos = vigente is not null && puedeDocumentos
            ? await _db.RequisitosDocumentales
                .AsNoTracking()
                .Where(r => r.MatriculaId == vigente.Id)
                .OrderBy(r => r.TipoDocumento)
                .ToListAsync()
            : new List<RequisitoDocumental>();

        var idsDocumentos = requisitos
            .Where(r => r.DocumentoId is not null)
            .Select(r => r.DocumentoId!.Value)
            .ToList();

        var documentos = idsDocumentos.Count == 0
            ? new List<Documento>()
            : await _db.Documentos
                .AsNoTracking()
                .Where(d => idsDocumentos.Contains(d.Id))
                .ToListAsync();

        var fichaFirmada = vigente is not null && puedeDocumentos
            ? await _db.Documentos
                .AsNoTracking()
                .Where(d => d.MatriculaId == vigente.Id && d.Tipo == "FICHA_FIRMADA" && d.Activo)
                .OrderByDescending(d => d.Id)
                .FirstOrDefaultAsync()
            : null;

        // MAT-05: prescripciones y últimas dosis. Solo con MEDICACION:LEER.
        var prescripciones = puedeMedicacion
            ? await _db.Prescripciones
                .AsNoTracking()
                .Where(p => p.EstudianteId == id)
                .OrderBy(p => p.VigenteHasta)
                .ToListAsync()
            : new List<Prescripcion>();

        var idsPrescripcion = prescripciones.Select(p => p.Id).ToList();
        var nombresPrescripcion = prescripciones.ToDictionary(p => p.Id, p => p.Medicamento);

        var ultimasDosis = idsPrescripcion.Count == 0
            ? new List<AdministracionMedicamento>()
            : await _db.AdministracionesMedicamento
                .AsNoTracking()
                .Where(d => idsPrescripcion.Contains(d.PrescripcionId))
                .OrderByDescending(d => d.AdministradoEn)
                .Take(10)
                .ToListAsync();

        var idsTens = ultimasDosis.Select(d => d.TensId).Distinct().ToList();
        var nombresTens = idsTens.Count == 0
            ? new Dictionary<int, string?>()
            : await _db.Funcionarios
                .AsNoTracking()
                .Where(f => idsTens.Contains(f.Id))
                .ToDictionaryAsync(f => f.Id, f => (string?)f.Nombre);

        // Quién registró cada nota de retiro (UTP/Convivencia): se muestra en
        // la ficha para saber quién la escribió y cuándo.
        var idsNotasRetiro = notasRetiro
            .Select(n => n.RegistradoPor)
            .Where(id => id is int)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();

        var nombresNotasRetiro = idsNotasRetiro.Count == 0
            ? new Dictionary<int, string>()
            : await _db.Funcionarios
                .AsNoTracking()
                .Where(f => idsNotasRetiro.Contains(f.Id))
                .ToDictionaryAsync(f => f.Id, f => f.Nombre);

        var perfil = new PerfilAlumno
        {
            Anio = anioConsulta.Value,
            Id = estudiante.Id,
            Nombre = estudiante.NombreCompleto,
            Rut = RutChileno.Formatear(estudiante.Identificador),
            FechaNacimiento = estudiante.FechaNacimiento,
            Edad = Edad(estudiante.FechaNacimiento),
            Nacionalidad = estudiante.Nacionalidad,
            Domicilio = estudiante.Domicilio,
            Comuna = estudiante.Comuna?.Nombre,
            SaleSolo = estudiante.SaleSoloFinalJornada,
            TieneSituacionMedica = salud?.TieneSituacionMedica,
            NecesidadesAtencion = salud?.NecesidadesAtencion,
            SaleAlBano = salud?.SaleAlBano,
            Matriculas = matriculas
                .Select(m => new PerfilAlumno.MatriculaPerfil
                {
                    Anio = m.Anio,
                    Curso = m.Curso?.Nombre,
                    Estado = m.Estado,
                    Tipo = m.Tipo,
                })
                .ToList(),
            Apoderados = vinculos
                .Where(v => v.Persona is not null)
                .Select(v => new PerfilAlumno.ApoderadoPerfil
                {
                    Nombre = NombrePersona(v.Persona!),
                    Rut = RutChileno.Formatear(v.Persona!.Identificador),
                    Vinculo = EtiquetaVinculo(v),
                    Telefono = v.Persona!.Telefono,
                    Correo = v.Persona!.Correo,
                    TieneRestriccion = v.TieneRestriccion == true,
                })
                .ToList(),
            Contactos = contactos
                .Select(c => new PerfilAlumno.ContactoPerfil
                {
                    Nombre = c.Nombre,
                    Telefono = c.Telefono,
                    Vinculo = c.Vinculo,
                })
                .ToList(),
            Retiros = retiros
                .Select(r => new PerfilAlumno.RetiroPerfil
                {
                    Nombre = r.Nombre,
                    Rut = string.IsNullOrWhiteSpace(r.Identificador) ? "—" : RutChileno.Formatear(r.Identificador),
                    Vinculo = r.Vinculo,
                })
                .ToList(),
            NotasRetiro = notasRetiro
                .Select(n => new PerfilAlumno.NotaRetiroPerfil
                {
                    Id = n.Id,
                    Tipo = n.Tipo,
                    Etiqueta = EtiquetaNotaRetiro(n.Tipo),
                    Detalle = n.Detalle,
                    VigenteDesde = n.VigenteDesde,
                    VigenteHasta = n.VigenteHasta,
                    RegistradoPorNombre = n.RegistradoPor is int autorId
                        ? nombresNotasRetiro.GetValueOrDefault(autorId)
                        : null,
                    RegistradoEn = n.RegistradoEn,
                    EsVigente = (n.VigenteDesde is null || n.VigenteDesde <= hoy)
                        && (n.VigenteHasta is null || n.VigenteHasta >= hoy),
                })
                .ToList(),
            PuedeNotaRetiro = puedeNotaRetiro,
            ObservacionesFamiliares = observacionesFamiliares
                .Select(o => new PerfilAlumno.ObservacionFamiliarPerfil
                {
                    Detalle = o.Detalle,
                    VigenteDesde = o.VigenteDesde,
                    VigenteHasta = o.VigenteHasta,
                    RegistradoEn = o.RegistradoEn,
                })
                .ToList(),
            PuedeObservacionFamiliar = puedeObservacionFamiliar,
            PuedeVerObservacionesFamiliares = puedeVerObservaciones,
            Situaciones = situaciones
                .Select(s => new PerfilAlumno.SituacionPerfil
                {
                    Tipo = s.Tipo,
                    Descripcion = s.Descripcion,
                    EnTratamiento = s.EnTratamiento,
                })
                .ToList(),
            Restricciones = restricciones
                .Select(r => $"{r.Tipo.ToLowerInvariant()}: {r.Descripcion}")
                .ToList(),
            ApoderadosAnteriores = vinculosAnteriores
                .Where(v => v.Persona is not null)
                .Select(v => new PerfilAlumno.ApoderadoPerfil
                {
                    Nombre = NombrePersona(v.Persona!),
                    Rut = RutChileno.Formatear(v.Persona!.Identificador),
                    Vinculo = EtiquetaVinculo(v),
                    Telefono = v.Persona!.Telefono,
                    Correo = v.Persona!.Correo,
                    TieneRestriccion = v.TieneRestriccion == true,
                    Hasta = v.VigenteHasta,
                })
                .ToList(),
            PieParticipa = apoyo?.ParticipaPie,
            PieDiagnostico = apoyo?.TieneDiagnostico,
            PieApoyos = apoyo?.ApoyosInformados,
            Versiones = versiones
                .Select(v => new PerfilAlumno.VersionPerfil
                {
                    Id = v.Id,
                    Numero = v.NumeroVersion,
                    Folio = v.Folio,
                    Estado = v.Estado,
                    GeneradaEn = v.GeneradaEn,
                    GeneradaPor = nombresFuncionarios.GetValueOrDefault(v.GeneradaPor),
                    MotivoCorreccion = v.MotivoCorreccion,
                })
                .ToList(),
            FolioFicha = ficha?.Folio,
            VersionFicha = ficha?.NumeroVersion,
            MatriculaId = vigente?.Id,
            PuedeConfirmar = vigente?.Estado is "FICHA_GENERADA" or "FIRMADA",
            PuedeAnular = vigente?.Estado is "BORRADOR" or "FICHA_GENERADA" or "FIRMADA",
            PuedeValidar = vigente?.Estado is "FIRMADA" or "CONFIRMADA"
                && vigente.ValidadaEn is null
                && User.HasClaim("permiso", "GENERAL:VALIDAR"),
            Autorizaciones = autorizaciones
                .Select(a =>
                {
                    var estado = Autorizaciones.EstadoEfectivo(a.Estado, a.VigenteHasta, hoy);

                    return new PerfilAlumno.AutorizacionPerfil
                    {
                        Id = a.Id,
                        Tipo = a.Tipo,
                        Etiqueta = EtiquetaAutorizacion(a.Tipo),
                        Estado = estado,
                        EstadoEtiqueta = Autorizaciones.EtiquetaEstado(estado),
                        FechaFirma = a.FechaFirma,
                        VigenteDesde = a.VigenteDesde,
                        VigenteHasta = a.VigenteHasta,
                        RevocadaEn = a.RevocadaEn,
                        MotivoRevocacion = a.MotivoRevocacion,
                        Alcances = alcances
                            .Where(x => x.AutorizacionId == a.Id)
                            .Select(x => $"{EtiquetaAlcance(x.Alcance)}: {(x.Otorgado ? "sí" : "no")}")
                            .ToList(),
                    };
                })
                .ToList(),
            PuedeVerFamilia = puedeFamilia,
            PuedeVerRetiro = puedeRetiro,
            PuedeVerSalud = puedeSalud,
            PuedeVerPie = puedePie,
            PuedeVerAutorizaciones = puedeAutorizaciones,
            PuedeEditarAutorizaciones = puedeEditarAutorizaciones,
            PuedeVerMedicacion = puedeMedicacion,
            PuedeRegistrarDosis = puedeRegistrarDosis,
            Prescripciones = prescripciones
                .Select(p => new PerfilAlumno.PrescripcionPerfil
                {
                    Id = p.Id,
                    Medicamento = p.Medicamento,
                    Dosis = $"{p.DosisCantidad} {p.DosisUnidad}",
                    Frecuencia = p.Frecuencia,
                    Horario = p.Horario,
                    VigenteHasta = p.VigenteHasta,
                    Estado = p.Estado,
                })
                .ToList(),
            UltimasDosis = ultimasDosis
                .Select(d => new PerfilAlumno.DosisPerfil
                {
                    Medicamento = nombresPrescripcion.GetValueOrDefault(d.PrescripcionId, "—"),
                    AdministradoEn = d.AdministradoEn,
                    Dosis = $"{d.DosisCantidad} {d.DosisUnidad}",
                    Tens = nombresTens.GetValueOrDefault(d.TensId),
                })
                .ToList(),
            PuedeCorregirFicha = puedeEditarMatricula && ficha is not null,
            // El certificado lo genera Secretaría (DOCUMENTOS:CREAR o EDITAR);
            // Dirección solo lo firma. Ver CertificadosController.
            PuedeEmitirCertificado = User.PuedeVerCertificados()
                && (User.HasClaim("permiso", "DOCUMENTOS:CREAR")
                    || User.HasClaim("permiso", "DOCUMENTOS:EDITAR"))
                && vigente is not null
                && vigente.Estado != "ANULADA"
                && (vigente.Estado is "FIRMADA" or "CONFIRMADA" || vigente.ValidadaEn is not null),
            // Tras una anulación se permite iniciar una matrícula nueva: el
            // índice único de la base ignora las anuladas.
            EsEgresado = esEgresado,
            Egreso = egreso is null ? null : EgresoPerfil(egreso, nombresEgreso),
            EgresosAnulados = egresos
                .Where(e => e.AnuladoEn is not null)
                .Select(e => EgresoPerfil(e, nombresEgreso))
                .ToList(),
            PuedeEditarEgreso = User.HasClaim("permiso", "EGRESO:EDITAR"),
            PuedeRegistrarEgreso = puedeRegistrarEgreso,
            PuedeEmitirConstancia = egreso is not null && User.HasClaim("permiso", "EGRESO:CREAR"),
            PuedeVerConstancias = User.HasClaim("permiso", "EGRESO:LEER")
                || User.HasClaim("permiso", "EGRESO:CREAR"),
            Constancias = constancias
                .Select(c => new PerfilAlumno.ConstanciaPerfil
                {
                    Id = c.Id,
                    Folio = c.Folio,
                    EmitidaEn = c.EmitidoEn,
                    Provisional = c.Provisional,
                })
                .ToList(),
            // El asistente se abre mientras la matrícula del año no esté cerrada:
            // un borrador se completa con los datos del estudiante y una anulada
            // se reemplaza. Con ficha ya generada el camino es «Corregir ficha».
            PuedeAbrirMatricula = puedeCrearMatricula
                && (vigente is null || vigente.Estado is "BORRADOR" or "ANULADA"),
            PuedeVerDocumentos = puedeDocumentos,
            PuedeSubirDocumentos = puedeSubirDocumentos,
            PuedeValidarDocumentacion = puedeValidarDocumentacion && ficha is not null,
            UbicacionOriginalFisico = ficha?.UbicacionOriginalFisico,
            EstadoValidacion = ficha?.EstadoValidacion ?? "PENDIENTE",
            ObservacionValidacion = ficha?.ObservacionValidacion,
            FechaFirmaFicha = ficha?.FechaFirma,
            FichaFirmadaDocumentoId = fichaFirmada?.Id,
            FichaFirmadaNombre = fichaFirmada?.NombreOriginal,
            FichaFirmadaSubidaEn = fichaFirmada?.SubidoEn,
            Documentos = requisitos
                .Select(r => new PerfilAlumno.DocumentoPerfil
                {
                    RequisitoId = r.Id,
                    Tipo = r.TipoDocumento,
                    Etiqueta = CatalogoDocumentos.Etiqueta(r.TipoDocumento),
                    Estado = r.Estado,
                    DocumentoId = documentos.FirstOrDefault(d => d.Id == r.DocumentoId)?.Id,
                    NombreArchivo = documentos.FirstOrDefault(d => d.Id == r.DocumentoId)?.NombreOriginal,
                    SubidoEn = documentos.FirstOrDefault(d => d.Id == r.DocumentoId)?.SubidoEn,
                    Sensibilidad = CatalogoDocumentos.Sensibilidad(r.TipoDocumento),
                    Observacion = r.Observacion,
                })
                .ToList(),
        };

        // MAT-13: la consulta del expediente deja rastro con las áreas efectivamente leídas.
        var areas = new List<string> { "GENERAL" };
        if (puedeFamilia)
        {
            areas.Add("FAMILIA");
        }

        if (puedeRetiro)
        {
            areas.Add("RETIRO");
        }

        if (puedeSalud)
        {
            areas.Add("SALUD");
        }

        if (puedeAutorizaciones)
        {
            areas.Add("AUTORIZACIONES");
        }

        if (puedeDocumentos)
        {
            areas.Add("DOCUMENTOS");
        }

        await _auditoria.RegistrarAsync(
            "LEER",
            "GENERAL",
            "alumnos_detalle",
            detalle: $"{{\"areas\":[{string.Join(",", areas.Select(area => $"\"{area}\""))}]}}",
            estudianteId: id);

        if (vigente is not null)
        {
            perfil.CursoActual = vigente.Curso?.Nombre;
            perfil.EstadoActual = vigente.Estado;
            perfil.ActualizadaEn = ultimoCambio?.CambiadoEn ?? vigente.UpdatedAt;

            var responsableActual = ultimoCambio?.FuncionarioId ?? vigente.CreadaPor;

            perfil.ActualizadaPor = responsableActual is int responsable
                ? nombresResponsables.GetValueOrDefault(responsable)
                : null;
            perfil.ValidadaEn = vigente.ValidadaEn;
            perfil.ValidadaPor = vigente.ValidadaPor is int validador
                ? nombresResponsables.GetValueOrDefault(validador)
                : null;
            perfil.ValidacionDocumentalEn = ficha?.ValidadoEn;
            perfil.ValidacionDocumentalPor = ficha?.ValidadoPor is int validadorDocumento
                ? nombresResponsables.GetValueOrDefault(validadorDocumento)
                : null;
        }

        return View(perfil);
    }

    /// <summary>
    /// Confirma la matrícula según el procedimiento oficial (MAT-04): sólo desde
    /// FICHA_GENERADA o FIRMADA y con una ficha vigente.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = PermisoPolicyProvider.Prefijo + "GENERAL:CREAR")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirmar(int id)
    {
        var matricula = await _db.Matriculas
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == id);

        if (matricula is null)
        {
            return NotFound();
        }

        var funcionarioId = int.TryParse(User.FindFirstValue("funcionario_id"), out var valor)
            ? valor
            : (int?)null;

        if (funcionarioId is null)
        {
            TempData["Aviso"] = "Inicie sesión como funcionario para confirmar la matrícula.";
            return RedirectToAction(nameof(Detalle), "Alumnos", new { id = matricula.EstudianteId }, "panel-documentos");
        }

        string? error = null;

        await _escritura.EjecutarAsync(funcionarioId.Value, async ct =>
        {
            error = await _registro.ConfirmarAsync(id, funcionarioId.Value, ct);
        }, HttpContext.RequestAborted);

        if (error is null)
        {
            TempData["Notificacion"] = "Matrícula confirmada según el procedimiento oficial.";
        }
        else
        {
            TempData["Aviso"] = error;
        }

        return RedirectToAction(nameof(Detalle), "Alumnos", new { id = matricula.EstudianteId }, "panel-documentos");
    }

    /// <summary>
    /// Anula la matrícula del año (BORRADOR, FICHA_GENERADA o FIRMADA →
    /// ANULADA). Exige motivo y permite iniciar una matrícula nueva.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = PermisoPolicyProvider.Prefijo + "GENERAL:CREAR")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Anular(int id, string? motivo)
    {
        var matricula = await _db.Matriculas
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == id);

        if (matricula is null)
        {
            return NotFound();
        }

        var funcionarioId = int.TryParse(User.FindFirstValue("funcionario_id"), out var valor)
            ? valor
            : (int?)null;

        if (funcionarioId is null)
        {
            TempData["Aviso"] = "Inicie sesión como funcionario para anular la matrícula.";
            return RedirectToAction(nameof(Detalle), "Alumnos", new { id = matricula.EstudianteId }, "panel-documentos");
        }

        string? error = null;

        await _escritura.EjecutarAsync(funcionarioId.Value, async ct =>
        {
            error = await _registro.AnularAsync(id, motivo, ct);
        }, HttpContext.RequestAborted);

        if (error is null)
        {
            TempData["Notificacion"] = "Matrícula anulada. Puede iniciar una matrícula nueva para el año.";
        }
        else
        {
            TempData["Aviso"] = error;
        }

        return RedirectToAction(nameof(Detalle), "Alumnos", new { id = matricula.EstudianteId }, "panel-documentos");
    }

    /// <summary>
    /// Validación institucional de Dirección (MAT-12): acto distinto de
    /// confirmar, sobre matrícula firmada o confirmada. Deja fecha y
    /// responsable, auditados por trigger.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = PermisoPolicyProvider.Prefijo + "GENERAL:VALIDAR")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Validar(int id)
    {
        var matricula = await _db.Matriculas
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == id);

        if (matricula is null)
        {
            return NotFound();
        }

        var funcionarioId = int.TryParse(User.FindFirstValue("funcionario_id"), out var valor)
            ? valor
            : (int?)null;

        if (funcionarioId is null)
        {
            TempData["Aviso"] = "Inicie sesión como funcionario para validar la matrícula.";
            return RedirectToAction(nameof(Detalle), "Alumnos", new { id = matricula.EstudianteId }, "panel-documentos");
        }

        string? error = null;

        await _escritura.EjecutarAsync(funcionarioId.Value, async ct =>
        {
            error = await _registro.ValidarAsync(id, funcionarioId.Value, ct);
        }, HttpContext.RequestAborted);

        if (error is null)
        {
            TempData["Notificacion"] = "Matrícula validada por Dirección.";
        }
        else
        {
            TempData["Aviso"] = error;
        }

        return RedirectToAction(nameof(Detalle), "Alumnos", new { id = matricula.EstudianteId }, "panel-documentos");
    }

    /// <summary>
    /// MAT-10: registra dónde queda el original en papel y el estado de la
    /// validación documental de la ficha vigente. Exige DOCUMENTOS:VALIDAR, el
    /// mismo permiso con que Dirección valida el área documental.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = PermisoPolicyProvider.Prefijo + "DOCUMENTOS:VALIDAR")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ValidarDocumentacion(
        int id, string? ubicacion, string? estado, string? observacion)
    {
        var matricula = await _db.Matriculas
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == id);

        if (matricula is null)
        {
            return NotFound();
        }

        var funcionarioId = int.TryParse(User.FindFirstValue("funcionario_id"), out var valor)
            ? valor
            : (int?)null;

        if (funcionarioId is null)
        {
            TempData["Aviso"] = "Inicie sesión como funcionario para validar la documentación.";
            return RedirectToAction(nameof(Detalle), "Alumnos", new { id = matricula.EstudianteId }, "panel-documentos");
        }

        string? error = null;

        await _escritura.EjecutarAsync(funcionarioId.Value, async ct =>
        {
            error = await _registro.ValidarDocumentacionAsync(
                id,
                funcionarioId.Value,
                ubicacion,
                estado ?? "PENDIENTE",
                observacion,
                ct);
        }, HttpContext.RequestAborted);

        if (error is null)
        {
            TempData["Notificacion"] = "Validación documental registrada en la ficha.";
        }
        else
        {
            TempData["Aviso"] = error;
        }

        return RedirectToAction(nameof(Detalle), "Alumnos", new { id = matricula.EstudianteId }, "panel-documentos");
    }

    /// <summary>
    /// Registra la recepción de la ficha firmada por el apoderado (transición
    /// FICHA_GENERADA → FIRMADA). El escaneo se incorpora en la Etapa II.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = PermisoPolicyProvider.Prefijo + "GENERAL:CREAR")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegistrarFirma(int id, string? fecha)
    {
        var matricula = await _db.Matriculas
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == id);

        if (matricula is null)
        {
            return NotFound();
        }

        var dia = DateOnly.TryParse(fecha, out var valor)
            ? valor
            : DateOnly.FromDateTime(DateTime.Today);

        var funcionarioId = int.TryParse(User.FindFirstValue("funcionario_id"), out var idFuncionario)
            ? idFuncionario
            : (int?)null;

        // Sin funcionario no hay responsable de la firma.
        if (funcionarioId is null)
        {
            TempData["Aviso"] = "Inicie sesión como funcionario para registrar la firma de la ficha.";
            return RedirectToAction(nameof(Detalle), "Alumnos", new { id = matricula.EstudianteId }, "panel-documentos");
        }

        string? error = null;

        await _escritura.EjecutarAsync(funcionarioId.Value, async ct =>
        {
            error = await _registro.RegistrarFirmaAsync(id, dia, ct);
        }, HttpContext.RequestAborted);

        TempData[error is null ? "Notificacion" : "Aviso"] =
            error ?? "Ficha firmada registrada. Queda pendiente la confirmación de Secretaría.";

        return RedirectToAction(nameof(Detalle), "Alumnos", new { id = matricula.EstudianteId }, "panel-documentos");
    }

    /// <summary>Sube o reemplaza el archivo de un requisito documental (MAT-06/07).</summary>
    [HttpPost]
    [Authorize(Policy = PermisoPolicyProvider.Prefijo + "DOCUMENTOS:CREAR")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(16 * 1024 * 1024)]
    public async Task<IActionResult> SubirDocumento(int id, int requisitoId, IFormFile? archivo)
    {
        var requisito = await _db.RequisitosDocumentales.FirstOrDefaultAsync(r => r.Id == requisitoId);

        if (requisito is null)
        {
            return NotFound();
        }

        var matricula = await _db.Matriculas
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == requisito.MatriculaId);

        if (matricula is null || matricula.EstudianteId != id)
        {
            return NotFound();
        }

        var funcionarioId = int.TryParse(User.FindFirstValue("funcionario_id"), out var idFuncionario)
            ? idFuncionario
            : (int?)null;

        if (funcionarioId is null)
        {
            TempData["Aviso"] = "Inicie sesión como funcionario para subir documentos.";
            return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-documentos");
        }

        var error = ExpedienteDocumentos.Validar(archivo);

        if (error is not null)
        {
            TempData["Aviso"] = error;
            return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-documentos");
        }

        ResultadoArchivo? guardado = null;
        var documentoId = 0;

        try
        {
            await _escritura.EjecutarAsync(funcionarioId.Value, async ct =>
            {
                guardado = await _documentos.GuardarAsync(archivo!, id, ct);

                var documento = new Documento
                {
                    EstudianteId = id,
                    MatriculaId = requisito.MatriculaId,
                    Tipo = requisito.TipoDocumento,
                    Sensibilidad = CatalogoDocumentos.Sensibilidad(requisito.TipoDocumento),
                    NombreOriginal = guardado.Nombre,
                    MimeType = guardado.Mime,
                    TamanoBytes = guardado.Tamano,
                    RutaAlmacenamiento = guardado.Ruta,
                    HashSha256 = guardado.Hash,
                    SubidoPor = funcionarioId.Value,
                    SubidoEn = DateTimeOffset.UtcNow,
                    ReemplazaId = requisito.DocumentoId,
                };

                if (requisito.DocumentoId is int anterior)
                {
                    var previo = await _db.Documentos.FirstOrDefaultAsync(d => d.Id == anterior, ct);

                    if (previo is not null)
                    {
                        previo.Activo = false;
                    }
                }

                _db.Documentos.Add(documento);
                await _db.SaveChangesAsync(ct);

                documentoId = documento.Id;
                requisito.DocumentoId = documento.Id;
                requisito.Estado = "RECIBIDO";
                requisito.RegistradoPor = funcionarioId.Value;
                requisito.UpdatedAt = DateTimeOffset.UtcNow;
                await _db.SaveChangesAsync(ct);
            }, HttpContext.RequestAborted);
        }
        catch (ArchivoInvalidoException ex)
        {
            if (guardado is not null)
            {
                _documentos.Eliminar(guardado.Ruta);
            }

            TempData["Aviso"] = ex.Message;
            return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-documentos");
        }
        catch (Exception ex) when (ex is DbUpdateException or IOException or UnauthorizedAccessException)
        {
            if (guardado is not null)
            {
                _documentos.Eliminar(guardado.Ruta);
            }

            TempData["Aviso"] = "No se pudo guardar el documento. Intente nuevamente.";
            return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-documentos");
        }

        await _auditoria.RegistrarAsync(
            "REEMPLAZAR",
            "DOCUMENTOS",
            "documento",
            detalle: $"{{\"evento\":\"subir_documento\",\"tipo\":\"{requisito.TipoDocumento}\"}}",
            estudianteId: id,
            recursoId: documentoId);

        TempData["Notificacion"] = $"Documento «{CatalogoDocumentos.Etiqueta(requisito.TipoDocumento)}» recibido.";
        return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-documentos");
    }

    /// <summary>Marca un requisito como no aplica o lo devuelve a pendiente (MAT-07).</summary>
    [HttpPost]
    [Authorize(Policy = PermisoPolicyProvider.Prefijo + "DOCUMENTOS:EDITAR")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarcarDocumento(int id, int requisitoId, string estado)
    {
        if (estado is not ("NO_APLICA" or "PENDIENTE"))
        {
            TempData["Aviso"] = "Estado documental no válido.";
            return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-documentos");
        }

        var requisito = await _db.RequisitosDocumentales.FirstOrDefaultAsync(r => r.Id == requisitoId);

        if (requisito is null)
        {
            return NotFound();
        }

        var matricula = await _db.Matriculas
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == requisito.MatriculaId);

        if (matricula is null || matricula.EstudianteId != id)
        {
            return NotFound();
        }

        var funcionarioId = int.TryParse(User.FindFirstValue("funcionario_id"), out var idFuncionario)
            ? idFuncionario
            : (int?)null;

        if (funcionarioId is null)
        {
            TempData["Aviso"] = "Inicie sesión como funcionario para actualizar el expediente.";
            return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-documentos");
        }

        await _escritura.EjecutarAsync(funcionarioId.Value, async ct =>
        {
            requisito.Estado = estado;
            requisito.DocumentoId = null;
            requisito.RegistradoPor = funcionarioId.Value;
            requisito.UpdatedAt = DateTimeOffset.UtcNow;
            await _db.SaveChangesAsync(ct);
        }, HttpContext.RequestAborted);

        await _auditoria.RegistrarAsync(
            "REEMPLAZAR",
            "DOCUMENTOS",
            "requisito_documental",
            detalle: $"{{\"evento\":\"estado_documento\",\"estado\":\"{estado}\"}}",
            estudianteId: id,
            recursoId: requisito.Id);

        TempData["Notificacion"] = $"«{CatalogoDocumentos.Etiqueta(requisito.TipoDocumento)}» quedó {(estado == "NO_APLICA" ? "como no aplica" : "pendiente")}.";
        return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-documentos");
    }

    /// <summary>
    /// Descarga un documento del expediente sólo si la sesión puede ver su área.
    /// Con <paramref name="ver"/> = true, un PDF o una imagen se abren en el
    /// navegador para revisarlos sin descargarlos.
    /// </summary>
    [HttpGet]
    [Authorize(Policy = PermisoPolicyProvider.Prefijo + "DOCUMENTOS:LEER")]
    public async Task<IActionResult> DescargarDocumento(int id, int documentoId, bool ver = false)
    {
        var documento = await _db.Documentos
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == documentoId && d.EstudianteId == id && d.Activo);

        if (documento is null)
        {
            return NotFound();
        }

        if (!PuedeVerSensibilidad(documento.Sensibilidad))
        {
            await _auditoria.RegistrarAsync(
                "DENEGADO",
                documento.Sensibilidad,
                "documento",
                estudianteId: id,
                recursoId: documento.Id);

            return Forbid();
        }

        var ruta = _documentos.RutaFisica(documento.RutaAlmacenamiento);

        if (ruta is null)
        {
            TempData["Aviso"] = "El archivo no está disponible en el servidor.";
            return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-documentos");
        }

        // Sólo PDF e imágenes se pueden mostrar dentro del navegador; cualquier
        // otro tipo se descarga igual. La vista previa no reemplaza la descarga.
        var vistaPrevia = ver
            && (documento.MimeType.Equals("application/pdf", StringComparison.OrdinalIgnoreCase)
                || documento.MimeType.StartsWith("image/", StringComparison.OrdinalIgnoreCase));

        await _auditoria.RegistrarAsync(
            vistaPrevia ? "LEER" : "DESCARGAR",
            "DOCUMENTOS",
            "documento",
            detalle: $"{{\"tipo\":\"{documento.Tipo}\",\"sensibilidad\":\"{documento.Sensibilidad}\"}}",
            estudianteId: id,
            recursoId: documento.Id);

        return vistaPrevia
            ? PhysicalFile(ruta, documento.MimeType)
            : PhysicalFile(ruta, documento.MimeType, documento.NombreOriginal);
    }

    /// <summary>Adjunta el escaneo de la ficha firmada a la versión vigente (MAT-09).</summary>
    [HttpPost]
    [Authorize(Policy = PermisoPolicyProvider.Prefijo + "DOCUMENTOS:CREAR")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(16 * 1024 * 1024)]
    public async Task<IActionResult> SubirFichaFirmada(int id, int matriculaId, IFormFile? archivo)
    {
        var matricula = await _db.Matriculas
            .FirstOrDefaultAsync(m => m.Id == matriculaId && m.EstudianteId == id);

        if (matricula is null)
        {
            return NotFound();
        }

        var ficha = await _db.FichaVersiones
            .FirstOrDefaultAsync(v => v.MatriculaId == matriculaId && v.Estado == "VIGENTE");

        if (ficha is null)
        {
            TempData["Aviso"] = "Genere la ficha antes de subir el escaneo firmado.";
            return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-documentos");
        }

        var funcionarioId = int.TryParse(User.FindFirstValue("funcionario_id"), out var idFuncionario)
            ? idFuncionario
            : (int?)null;

        if (funcionarioId is null)
        {
            TempData["Aviso"] = "Inicie sesión como funcionario para subir el escaneo.";
            return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-documentos");
        }

        var error = ExpedienteDocumentos.Validar(archivo);

        if (error is not null)
        {
            TempData["Aviso"] = error;
            return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-documentos");
        }

        ResultadoArchivo? guardado = null;
        var documentoId = 0;

        try
        {
            await _escritura.EjecutarAsync(funcionarioId.Value, async ct =>
            {
                guardado = await _documentos.GuardarAsync(archivo!, id, ct);

                // La ficha cerrada no se edita (trigger del DDL): el escaneo queda
                // como documento de la matrícula y reemplaza al anterior.
                var anterior = await _db.Documentos
                    .Where(d => d.MatriculaId == matriculaId && d.Tipo == "FICHA_FIRMADA" && d.Activo)
                    .OrderByDescending(d => d.Id)
                    .FirstOrDefaultAsync(ct);

                var documento = new Documento
                {
                    EstudianteId = id,
                    MatriculaId = matriculaId,
                    Tipo = "FICHA_FIRMADA",
                    Sensibilidad = "GENERAL",
                    NombreOriginal = guardado.Nombre,
                    MimeType = guardado.Mime,
                    TamanoBytes = guardado.Tamano,
                    RutaAlmacenamiento = guardado.Ruta,
                    HashSha256 = guardado.Hash,
                    SubidoPor = funcionarioId.Value,
                    SubidoEn = DateTimeOffset.UtcNow,
                    ReemplazaId = anterior?.Id,
                };

                if (anterior is not null)
                {
                    anterior.Activo = false;
                }

                _db.Documentos.Add(documento);
                await _db.SaveChangesAsync(ct);

                documentoId = documento.Id;

                if (matricula.Estado == "FICHA_GENERADA")
                {
                    matricula.Estado = "FIRMADA";
                }

                matricula.UpdatedAt = DateTimeOffset.UtcNow;
                await _db.SaveChangesAsync(ct);
            }, HttpContext.RequestAborted);
        }
        catch (ArchivoInvalidoException ex)
        {
            if (guardado is not null)
            {
                _documentos.Eliminar(guardado.Ruta);
            }

            TempData["Aviso"] = ex.Message;
            return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-documentos");
        }
        catch (Exception ex) when (ex is DbUpdateException or IOException or UnauthorizedAccessException)
        {
            if (guardado is not null)
            {
                _documentos.Eliminar(guardado.Ruta);
            }

            TempData["Aviso"] = "No se pudo guardar el escaneo. Intente nuevamente.";
            return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-documentos");
        }

        await _auditoria.RegistrarAsync(
            "REEMPLAZAR",
            "DOCUMENTOS",
            "documento",
            detalle: "{\"evento\":\"subir_ficha_firmada\"}",
            estudianteId: id,
            recursoId: documentoId);

        TempData["Notificacion"] = "Escaneo de la ficha firmada adjuntado a la versión vigente.";
        return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-documentos");
    }

    /// <summary>
    /// Registra una nota de retiro: orden de alejamiento, retiro autorizado o
    /// retiro no autorizado. La escribe UTP (o Secretaría) y queda auditada.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = PermisoPolicyProvider.Prefijo + "RETIRO:EDITAR")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AgregarNotaRetiro(
        int id, string tipo, string? detalle, string? vigenteHasta)
    {
        var tiposValidos = new[] { "ORDEN_ALEJAMIENTO", "AUTORIZADO", "NO_AUTORIZADO" };
        var tipoLimpio = (tipo ?? string.Empty).Trim().ToUpperInvariant();

        if (!tiposValidos.Contains(tipoLimpio))
        {
            TempData["Aviso"] = "Seleccione una situación de retiro válida.";
            return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-retiro");
        }

        if (string.IsNullOrWhiteSpace(detalle))
        {
            TempData["Aviso"] = "Escriba el detalle de la nota de retiro.";
            return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-retiro");
        }

        var funcionarioId = int.TryParse(User.FindFirstValue("funcionario_id"), out var valor)
            ? valor
            : (int?)null;

        if (funcionarioId is null)
        {
            TempData["Aviso"] = "Inicie sesión como funcionario para registrar la nota de retiro.";
            return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-retiro");
        }

        var nota = new NotaRetiro
        {
            EstudianteId = id,
            Tipo = tipoLimpio,
            Detalle = detalle.Trim()[..Math.Min(1000, detalle.Trim().Length)],
            VigenteDesde = DateOnly.FromDateTime(DateTime.Today),
            VigenteHasta = DateOnly.TryParse(vigenteHasta, out var vence) ? vence : null,
            RegistradoPor = funcionarioId.Value,
            RegistradoEn = DateTimeOffset.UtcNow,
        };

        await _escritura.EjecutarAsync(funcionarioId.Value, ct =>
        {
            _db.NotasRetiro.Add(nota);
            return Task.CompletedTask;
        }, HttpContext.RequestAborted);

        await _auditoria.RegistrarAsync(
            "CREAR",
            "RETIRO",
            "nota_retiro",
            detalle: $"{{\"evento\":\"nota_retiro\",\"tipo\":\"{tipoLimpio}\"}}",
            estudianteId: id,
            recursoId: nota.Id);

        TempData["Notificacion"] = "Nota de retiro registrada.";

        return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-retiro");
    }

    /// <summary>
    /// Levanta (cierra) una nota de retiro vigente: fija su VigenteHasta en
    /// hoy. No borra la nota; queda en el historial como cerrada. La escriben
    /// UTP/Convivencia con RETIRO:EDITAR y queda auditada.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = PermisoPolicyProvider.Prefijo + "RETIRO:EDITAR")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LevantarNotaRetiro(int id, int notaId)
    {
        var nota = await _db.NotasRetiro
            .FirstOrDefaultAsync(n => n.Id == notaId && n.EstudianteId == id);

        if (nota is null)
        {
            TempData["Aviso"] = "La nota de retiro no existe para este estudiante.";
            return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-retiro");
        }

        var hoy = DateOnly.FromDateTime(DateTime.Today);

        if (nota.VigenteHasta is DateOnly hasta && hasta < hoy)
        {
            TempData["Aviso"] = "La nota ya venció; no hay nada que levantar.";
            return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-retiro");
        }

        var funcionarioId = int.TryParse(User.FindFirstValue("funcionario_id"), out var valor)
            ? valor
            : (int?)null;

        if (funcionarioId is null)
        {
            TempData["Aviso"] = "Inicie sesión como funcionario para levantar la nota de retiro.";
            return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-retiro");
        }

        await _escritura.EjecutarAsync(funcionarioId.Value, ct =>
        {
            nota.VigenteHasta = hoy;
            return Task.CompletedTask;
        }, HttpContext.RequestAborted);

        await _auditoria.RegistrarAsync(
            "EDITAR",
            "RETIRO",
            "nota_retiro",
            detalle: "{\"evento\":\"nota_retiro_levantada\"}",
            estudianteId: id,
            recursoId: nota.Id);

        TempData["Notificacion"] = "Nota de retiro levantada.";

        return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-retiro");
    }

    /// <summary>
    /// Registra una observación de situación familiar (pasos/21). La escriben
    /// UTP y Convivencia con el permiso del área; queda auditada.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = PermisoPolicyProvider.Prefijo + "SITUACION_FAMILIAR:CREAR")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AgregarObservacionFamiliar(
        int id, string? detalle, string? vigenteHasta)
    {
        if (string.IsNullOrWhiteSpace(detalle))
        {
            TempData["Aviso"] = "Escriba el detalle de la observación de situación familiar.";
            return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-general-contactos");
        }

        var funcionarioId = int.TryParse(User.FindFirstValue("funcionario_id"), out var valor)
            ? valor
            : (int?)null;

        if (funcionarioId is null)
        {
            TempData["Aviso"] = "Inicie sesión como funcionario para registrar la observación.";
            return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-general-contactos");
        }

        var observacion = new ObservacionSituacionFamiliar
        {
            EstudianteId = id,
            Detalle = detalle.Trim()[..Math.Min(2000, detalle.Trim().Length)],
            VigenteDesde = DateOnly.FromDateTime(DateTime.Today),
            VigenteHasta = DateOnly.TryParse(vigenteHasta, out var vence) ? vence : null,
            RegistradoPor = funcionarioId.Value,
            RegistradoEn = DateTimeOffset.UtcNow,
        };

        await _escritura.EjecutarAsync(funcionarioId.Value, ct =>
        {
            _db.ObservacionesFamiliares.Add(observacion);
            return Task.CompletedTask;
        }, HttpContext.RequestAborted);

        await _auditoria.RegistrarAsync(
            "CREAR",
            "SITUACION_FAMILIAR",
            "observacion_situacion_familiar",
            detalle: "{\"evento\":\"observacion_familiar\"}",
            estudianteId: id,
            recursoId: observacion.Id);

        TempData["Notificacion"] = "Observación de situación familiar registrada.";

        return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-general-contactos");
    }

    private static string EtiquetaNotaRetiro(string tipo) => tipo switch
    {
        "ORDEN_ALEJAMIENTO" => "Orden de alejamiento",
        "AUTORIZADO" => "Retiro autorizado",
        "NO_AUTORIZADO" => "Retiro no autorizado",
        _ => tipo,
    };

    /// <summary>
    /// MAT-05: registra una dosis administrada por un TENS. El trigger valida
    /// rol TENS activo, orden VIGENTE validada y autorización otorgada vigente.
    /// Base legal: Código Sanitario (DFL 725) arts. 112-113 y Decreto 90 —
    /// el TENS solo administra con indicación médica y bajo supervisión. El
    /// registro es administrativo, no una ficha clínica.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = PermisoPolicyProvider.Prefijo + "MEDICACION:CREAR")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegistrarDosis(int id, int prescripcionId, string? administradoEn, string? incidencias)
    {
        // La funcionalidad existe pero el protocolo TENS (MAT-05) no está
        // aprobado: se bloquea en el servidor, no sólo en la vista.
        if (!_configuracion.GetValue("Medicacion:Habilitada", false))
        {
            TempData["Aviso"] = "El registro de medicación está deshabilitado: falta la aprobación del protocolo TENS (MAT-05).";
            return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-medicacion");
        }

        var funcionarioId = int.TryParse(User.FindFirstValue("funcionario_id"), out var valor)
            ? valor
            : (int?)null;

        if (funcionarioId is null)
        {
            TempData["Aviso"] = "Inicie sesión como funcionario TENS para registrar la dosis.";
            return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-medicacion");
        }

        // La fecha del formulario es hora de Chile, aunque el servidor esté en UTC.
        var cuando = HoraChile.Interpretar(administradoEn);

        try
        {
            string? error = null;
            await _escritura.EjecutarAsync(funcionarioId.Value, async ct =>
            {
                var prescripcion = await _db.Prescripciones
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.Id == prescripcionId && p.EstudianteId == id, ct);

                if (prescripcion is null)
                {
                    error = "La prescripción no corresponde al estudiante.";
                    return;
                }

                _db.AdministracionesMedicamento.Add(new AdministracionMedicamento
                {
                    PrescripcionId = prescripcionId,
                    AdministradoEn = cuando,
                    DosisCantidad = prescripcion.DosisCantidad,
                    DosisUnidad = prescripcion.DosisUnidad,
                    TensId = funcionarioId.Value,
                    Incidencias = string.IsNullOrWhiteSpace(incidencias) ? null : incidencias.Trim(),
                });
                await _db.SaveChangesAsync(ct);
            }, HttpContext.RequestAborted);

            if (error is not null)
            {
                TempData["Aviso"] = error;
            }
            else
            {
                await _auditoria.RegistrarAsync("CREAR", "MEDICACION", "administracion_medicamento",
                    detalle: "{\"evento\":\"registrar_dosis\"}", estudianteId: id, recursoId: prescripcionId);
                TempData["Notificacion"] = "Dosis registrada por TENS.";
            }
        }
        catch (Exception ex) when (ex.InnerException?.Message.Contains("Solo un funcionario con rol TENS") == true
            || ex.Message.Contains("Solo un funcionario con rol TENS"))
        {
            TempData["Aviso"] = "Solo un funcionario con rol TENS activo puede registrar dosis.";
        }
        catch (DbUpdateException)
        {
            TempData["Aviso"] = "No se pudo registrar: revise orden vigente, validada y autorización otorgada.";
        }

        return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-medicacion");
    }

    /// <summary>
    /// MAT-04: revoca una autorización otorgada. Exige motivo y conserva la firma
    /// y la fecha originales; la difusión queda bloqueada desde ese momento.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = PermisoPolicyProvider.Prefijo + "AUTORIZACIONES:EDITAR")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RevocarAutorizacion(int id, int autorizacionId, string? motivo)
    {
        var funcionarioId = int.TryParse(User.FindFirstValue("funcionario_id"), out var valor)
            ? valor
            : (int?)null;

        if (funcionarioId is null)
        {
            TempData["Aviso"] = "Inicie sesión como funcionario para revocar una autorización.";
            return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-autorizaciones");
        }

        string? error = null;

        await _escritura.EjecutarAsync(funcionarioId.Value, async ct =>
        {
            error = await _registro.RevocarAutorizacionAsync(autorizacionId, id, motivo, funcionarioId.Value, ct);
        }, HttpContext.RequestAborted);

        if (error is null)
        {
            await _auditoria.RegistrarAsync(
                "REEMPLAZAR",
                "AUTORIZACIONES",
                "autorizacion",
                detalle: "{\"evento\":\"revocar_autorizacion\"}",
                estudianteId: id,
                recursoId: autorizacionId);

            TempData["Notificacion"] = "Autorización revocada. Se conserva la firma y la fecha originales.";
        }
        else
        {
            TempData["Aviso"] = error;
        }

        return RedirectToAction(nameof(Detalle), "Alumnos", new { id }, "panel-autorizaciones");
    }

    private bool PuedeVerSensibilidad(string sensibilidad) =>
        CatalogoDocumentos.VisiblePara(sensibilidad, area => Puede(area));

    private static string EtiquetaAutorizacion(string tipo) => tipo switch
    {
        "IMAGEN" => "Uso de imagen",
        "CONVIVENCIA" => "Convivencia Escolar",
        "PIE" => "Profesionales no pedagogos del PIE",
        "MEDICACION" => "Medicación",
        _ => tipo,
    };

    private static string EtiquetaAlcance(string alcance) => alcance switch
    {
        "CAPTACION_INTERNA" => "Captación interna",
        "SITIO_INSTITUCIONAL" => "Sitio institucional",
        "REDES_SOCIALES" => "Redes sociales",
        "OTROS_MEDIOS" => "Otros medios",
        _ => alcance,
    };

    /// <summary>
    /// Ordena el listado por la columna elegida. Los valores vacíos se mandan al
    /// final para que no se mezclen con los datos reales.
    /// </summary>
    private static IEnumerable<AlumnoListado> Ordenar(
        IEnumerable<AlumnoListado> filas,
        string orden,
        bool descendente)
    {
        static string ConValor(string? valor) => string.IsNullOrWhiteSpace(valor) ? "\uffff" : valor;

        return orden switch
        {
            "rut" => descendente
                ? filas.OrderByDescending(a => NumeroRut(a.Rut))
                : filas.OrderBy(a => NumeroRut(a.Rut)),
            "curso" => descendente
                ? filas.OrderByDescending(a => ConValor(a.Curso), StringComparer.CurrentCulture)
                : filas.OrderBy(a => ConValor(a.Curso), StringComparer.CurrentCulture),
            "estado" => descendente
                ? filas.OrderByDescending(a => a.EstadoTexto, StringComparer.CurrentCulture)
                : filas.OrderBy(a => a.EstadoTexto, StringComparer.CurrentCulture),
            "tipo" => descendente
                ? filas.OrderByDescending(a => a.TipoTexto, StringComparer.CurrentCulture)
                : filas.OrderBy(a => a.TipoTexto, StringComparer.CurrentCulture),
            "comuna" => descendente
                ? filas.OrderByDescending(a => ConValor(a.Comuna), StringComparer.CurrentCulture)
                : filas.OrderBy(a => ConValor(a.Comuna), StringComparer.CurrentCulture),
            "pendientes" => descendente
                ? filas.OrderByDescending(a => a.Pendientes)
                : filas.OrderBy(a => a.Pendientes),
            _ => descendente
                ? filas.OrderByDescending(a => a.Nombre, StringComparer.CurrentCulture)
                : filas.OrderBy(a => a.Nombre, StringComparer.CurrentCulture),
        };
    }

    /// <summary>
    /// Cuerpo numérico del RUN (sin dígito verificador), para ordenar
    /// 9.111.111 antes que 24.455.667 y no por el texto con puntos.
    /// </summary>
    private static long NumeroRut(string rut)
    {
        var cuerpo = rut.Split('-')[0];
        var digitos = new string(cuerpo.Where(char.IsDigit).ToArray());

        return long.TryParse(digitos, out var numero) ? numero : 0;
    }

    private static string NombrePersona(Persona persona) =>
        string.Join(' ', new[] { persona.Nombres, persona.Apellidos }
            .Where(parte => !string.IsNullOrWhiteSpace(parte)));

    private static string EtiquetaVinculo(EstudiantePersona vinculo) => vinculo.TipoApoderado switch
    {
        "PRINCIPAL" => ConVinculo("Apoderado principal", vinculo.Vinculo),
        "SECUNDARIO" => ConVinculo("Apoderado secundario", vinculo.Vinculo),
        _ => vinculo.Parentesco switch
        {
            "MADRE" => "Madre",
            "PADRE" => "Padre",
            _ => vinculo.Vinculo ?? "Vínculo no declarado",
        },
    };

    private static string ConVinculo(string etiqueta, string? vinculo) =>
        string.IsNullOrWhiteSpace(vinculo) ? etiqueta : $"{etiqueta} · {vinculo}";

    private static int? Edad(DateOnly nacimiento)
    {
        if (nacimiento == default)
        {
            return null;
        }

        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var edad = hoy.Year - nacimiento.Year;

        if (nacimiento > hoy.AddYears(-edad))
        {
            edad--;
        }

        return edad;
    }

    /// <summary>
    /// Elimina por completo al alumno y todos sus registros relacionados (hard delete).
    /// Sólo Secretaría y Dirección. Exige confirmación y motivo en la vista.
    /// Trabaja sobre la base local (sistema complementario).
    /// </summary>
    [HttpPost]
    [Authorize(Policy = PermisoPolicyProvider.Prefijo + "GENERAL:LEER")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Eliminar(int id, string? motivo)
    {
        if (!User.IsInRole("SECRETARIA") && !User.IsInRole("DIRECCION"))
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(motivo))
        {
            TempData["Aviso"] = "Escriba el motivo de la eliminación.";
            return RedirectToAction(nameof(Detalle), new { id });
        }

        var estudiante = await _db.Estudiantes
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id);

        if (estudiante is null)
        {
            return NotFound();
        }

        var funcionarioId = int.TryParse(User.FindFirstValue("funcionario_id"), out var valor)
            ? valor
            : (int?)null;

        var error = await _eliminar.EliminarAsync(id, HttpContext.RequestAborted);

        if (error is not null)
        {
            TempData["Aviso"] = error;
            return RedirectToAction(nameof(Detalle), new { id });
        }

        await _auditoria.RegistrarAsync(
            "ELIMINAR",
            "GENERAL",
            "estudiante",
            detalle: $"{{\"evento\":\"eliminar_alumno\",\"estudiante_id\":{id},\"nombre\":\"{estudiante.NombreCompleto}\",\"motivo\":\"{motivo.Trim()}\"}}");

        TempData["Notificacion"] = $"Alumno {estudiante.NombreCompleto} eliminado.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Quita las tildes para comparar nombres como los escribe el usuario.</summary>
    private static string SinTildes(string valor)
    {
        var descompuesto = valor.Normalize(System.Text.NormalizationForm.FormD);
        var limpio = new System.Text.StringBuilder(descompuesto.Length);

        foreach (var caracter in descompuesto)
        {
            var categoria = System.Globalization.CharUnicodeInfo.GetUnicodeCategory(caracter);

            if (categoria != System.Globalization.UnicodeCategory.NonSpacingMark)
            {
                limpio.Append(caracter);
            }
        }

        return limpio.ToString();
    }
}
