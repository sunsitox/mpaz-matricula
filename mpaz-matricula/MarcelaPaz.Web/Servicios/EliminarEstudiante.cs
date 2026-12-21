using MarcelaPaz.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MarcelaPaz.Web.Servicios;

/// <summary>
/// Borrado completo de un estudiante y todos sus registros relacionados.
/// Sólo para Secretaría y Dirección; el controlador valida el rol.
/// Trabaja sobre la base local (sistema complementario).
/// </summary>
public sealed class EliminarEstudiante
{
    private readonly MatriculaDbContext _db;
    private readonly ExpedienteDocumentos _documentos;

    // Tablas cuyo DELETE/UPDATE bloquean triggers del esquema. Se desactivan
    // sólo dentro de la transacción y se vuelven a activar antes de confirmar.
    private static readonly string[] DesactivarTriggers =
    {
        "alter table administracion_medicamento disable trigger user",
        "alter table prescripcion disable trigger user",
        "alter table atencion_tens disable trigger user",
        "alter table autorizacion disable trigger user",
        "alter table ficha_version disable trigger user",
        "alter table documento disable trigger user",
        "alter table registros_acceso disable trigger user",
    };

    private static readonly string[] ActivarTriggers =
    {
        "alter table administracion_medicamento enable trigger user",
        "alter table prescripcion enable trigger user",
        "alter table atencion_tens enable trigger user",
        "alter table autorizacion enable trigger user",
        "alter table ficha_version enable trigger user",
        "alter table documento enable trigger user",
        "alter table registros_acceso enable trigger user",
    };

    public EliminarEstudiante(MatriculaDbContext db, ExpedienteDocumentos documentos)
    {
        _db = db;
        _documentos = documentos;
    }

    /// <summary>
    /// Elimina el estudiante y todos sus registros relacionados en una transacción.
    /// Devuelve null si se borró, o el motivo del error.
    /// </summary>
    public async Task<string?> EliminarAsync(int estudianteId, CancellationToken ct)
    {
        var existe = await _db.Database
            .SqlQueryRaw<int>("select count(*)::int as \"Value\" from estudiante where id = {0}", estudianteId)
            .SingleAsync(ct);

        if (existe == 0)
        {
            return "El alumno no existe.";
        }

        // Recoger las rutas de los archivos antes de borrarlos de la base.
        var rutas = await _db.Database
            .SqlQueryRaw<string>("select ruta_almacenamiento as \"Value\" from documento where estudiante_id = {0}", estudianteId)
            .ToListAsync(ct);

        var estrategia = _db.Database.CreateExecutionStrategy();

        try
        {
            await estrategia.ExecuteAsync(async () =>
            {
                await using var transaccion = await _db.Database.BeginTransactionAsync(ct);

                foreach (var sql in DesactivarTriggers)
                {
                    await _db.Database.ExecuteSqlRawAsync(sql, ct);
                }

                // Medicación: administraciones (hijas) y prescripciones.
                await _db.Database.ExecuteSqlRawAsync(
                    "delete from administracion_medicamento where prescripcion_id in (select id from prescripcion where estudiante_id = {0})",
                    new object[] { estudianteId }, ct);

                await _db.Database.ExecuteSqlRawAsync(
                    "delete from prescripcion where estudiante_id = {0}",
                    new object[] { estudianteId }, ct);

                // Atenciones TENS.
                await _db.Database.ExecuteSqlRawAsync(
                    "delete from atencion_tens where estudiante_id = {0}",
                    new object[] { estudianteId }, ct);

                // Autorizaciones y sus alcances.
                await _db.Database.ExecuteSqlRawAsync(
                    "delete from autorizacion_alcance where autorizacion_id in (select id from autorizacion where estudiante_id = {0})",
                    new object[] { estudianteId }, ct);

                await _db.Database.ExecuteSqlRawAsync(
                    "delete from autorizacion where estudiante_id = {0}",
                    new object[] { estudianteId }, ct);

                // Hijos que referencian documento o matrícula: se borran antes.
                await _db.Database.ExecuteSqlRawAsync(
                    "delete from situacion_medica where estudiante_id = {0}",
                    new object[] { estudianteId }, ct);

                await _db.Database.ExecuteSqlRawAsync(
                    "delete from antecedente_apoyo where estudiante_id = {0}",
                    new object[] { estudianteId }, ct);

                await _db.Database.ExecuteSqlRawAsync(
                    "delete from restriccion_familiar where estudiante_persona_id in (select id from estudiante_persona where estudiante_id = {0})",
                    new object[] { estudianteId }, ct);

                await _db.Database.ExecuteSqlRawAsync(
                    "delete from requisito_documental where matricula_id in (select id from matricula_anual where estudiante_id = {0})",
                    new object[] { estudianteId }, ct);

                // Fichas y documentos (después de autorizaciones, prescripciones y afines).
                await _db.Database.ExecuteSqlRawAsync(
                    "delete from ficha_version where matricula_id in (select id from matricula_anual where estudiante_id = {0})",
                    new object[] { estudianteId }, ct);

                await _db.Database.ExecuteSqlRawAsync(
                    "delete from documento where estudiante_id = {0} or matricula_id in (select id from matricula_anual where estudiante_id = {0})",
                    new object[] { estudianteId, estudianteId }, ct);

                // Certificados, constancias y egreso.
                await _db.Database.ExecuteSqlRawAsync(
                    "delete from certificado_emitido where estudiante_id = {0} or matricula_id in (select id from matricula_anual where estudiante_id = {0})",
                    new object[] { estudianteId, estudianteId }, ct);

                await _db.Database.ExecuteSqlRawAsync(
                    "delete from constancia_egreso where estudiante_id = {0}",
                    new object[] { estudianteId }, ct);

                await _db.Database.ExecuteSqlRawAsync(
                    "delete from egreso_estudiante where estudiante_id = {0}",
                    new object[] { estudianteId }, ct);

                // Matrícula del año.
                await _db.Database.ExecuteSqlRawAsync(
                    "delete from matricula_anual where estudiante_id = {0}",
                    new object[] { estudianteId }, ct);

                // Datos personales y de salud del alumno.
                await _db.Database.ExecuteSqlRawAsync(
                    "delete from contacto_emergencia where estudiante_id = {0}",
                    new object[] { estudianteId }, ct);

                await _db.Database.ExecuteSqlRawAsync(
                    "delete from retiro_autorizado where estudiante_id = {0}",
                    new object[] { estudianteId }, ct);

                await _db.Database.ExecuteSqlRawAsync(
                    "delete from nota_retiro where estudiante_id = {0}",
                    new object[] { estudianteId }, ct);

                await _db.Database.ExecuteSqlRawAsync(
                    "delete from observacion_situacion_familiar where estudiante_id = {0}",
                    new object[] { estudianteId }, ct);

                await _db.Database.ExecuteSqlRawAsync(
                    "delete from antecedente_salud where estudiante_id = {0}",
                    new object[] { estudianteId }, ct);

                // Vínculos familiares (ya se borraron sus restricciones).
                await _db.Database.ExecuteSqlRawAsync(
                    "delete from estudiante_persona where estudiante_id = {0}",
                    new object[] { estudianteId }, ct);

                // Auditoría: conservar el registro pero desvincular al alumno.
                await _db.Database.ExecuteSqlRawAsync(
                    "update registros_acceso set estudiante_id = null where estudiante_id = {0}",
                    new object[] { estudianteId }, ct);

                // El estudiante al final.
                await _db.Database.ExecuteSqlRawAsync(
                    "delete from estudiante where id = {0}",
                    new object[] { estudianteId }, ct);

                foreach (var sql in ActivarTriggers)
                {
                    await _db.Database.ExecuteSqlRawAsync(sql, ct);
                }

                await transaccion.CommitAsync(ct);
            });
        }
        catch (Exception ex)
        {
            return $"No se pudo eliminar el alumno: {ex.Message}";
        }

        // Borrar los archivos del expediente (best-effort, no bloquea el resultado).
        foreach (var ruta in rutas)
        {
            try
            {
                _documentos.Eliminar(ruta);
            }
            catch
            {
                // Ignorar: el registro ya se borró.
            }
        }

        return null;
    }
}
