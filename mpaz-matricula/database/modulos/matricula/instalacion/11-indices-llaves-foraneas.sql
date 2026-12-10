-- =====================================================================
-- MPAZ Web · Matrícula — Instalación 11 (copia del paso 36)
-- Índice para cada llave foránea que no tenía ninguno.
--
-- Revisión del esquema en producción (10-12-2026): de las 81 llaves
-- foráneas de mpaz_matricula, sólo 33 tenían un índice que las cubriera.
-- Sin índice, PostgreSQL recorre la tabla completa cada vez que cambia o
-- se borra la fila padre (alumno, curso, funcionario, documento), y las
-- consultas por esas columnas también recorren todo. Con 275 matrículas
-- no se nota; con diez años de historial, sí.
--
-- Se incluyen las 47 llaves sin cobertura por columna inicial. Queda
-- fuera prescripcion (autorizacion_id, estudiante_id, tipo_autorizacion):
-- su búsqueda ya la resuelve el único prescripcion_autorizacion_id_key.
--
-- No cambia datos ni comportamiento: sólo agrega índices. Re-ejecutable
-- (IF NOT EXISTS). Ejecutar después del paso 35.
-- =====================================================================

SET search_path = mpaz_matricula, public;

CREATE INDEX IF NOT EXISTS ix_administracion_medicamento_corrige_a_id
    ON administracion_medicamento (corrige_a_id);
CREATE INDEX IF NOT EXISTS ix_administracion_medicamento_tens_id
    ON administracion_medicamento (tens_id);
CREATE INDEX IF NOT EXISTS ix_antecedente_apoyo_documento_id
    ON antecedente_apoyo (documento_id);
CREATE INDEX IF NOT EXISTS ix_atencion_tens_tens_id
    ON atencion_tens (tens_id);
CREATE INDEX IF NOT EXISTS ix_autorizacion_documento_id
    ON autorizacion (documento_id);
CREATE INDEX IF NOT EXISTS ix_autorizacion_ficha_version_id
    ON autorizacion (ficha_version_id);
CREATE INDEX IF NOT EXISTS ix_autorizacion_firmante_persona_id
    ON autorizacion (firmante_persona_id);
CREATE INDEX IF NOT EXISTS ix_autorizacion_plantilla_id_tipo
    ON autorizacion (plantilla_id, tipo);
CREATE INDEX IF NOT EXISTS ix_autorizacion_revocada_registrada_por
    ON autorizacion (revocada_registrada_por);
CREATE INDEX IF NOT EXISTS ix_certificado_emitido_anulado_por
    ON certificado_emitido (anulado_por);
CREATE INDEX IF NOT EXISTS ix_certificado_emitido_emitido_por
    ON certificado_emitido (emitido_por);
CREATE INDEX IF NOT EXISTS ix_certificado_emitido_matricula_id
    ON certificado_emitido (matricula_id);
CREATE INDEX IF NOT EXISTS ix_constancia_egreso_anulado_por
    ON constancia_egreso (anulado_por);
CREATE INDEX IF NOT EXISTS ix_constancia_egreso_egreso_id
    ON constancia_egreso (egreso_id);
CREATE INDEX IF NOT EXISTS ix_constancia_egreso_emitido_por
    ON constancia_egreso (emitido_por);
CREATE INDEX IF NOT EXISTS ix_contacto_emergencia_estudiante_id
    ON contacto_emergencia (estudiante_id);
CREATE INDEX IF NOT EXISTS ix_documento_reemplaza_id
    ON documento (reemplaza_id);
CREATE INDEX IF NOT EXISTS ix_documento_subido_por
    ON documento (subido_por);
CREATE INDEX IF NOT EXISTS ix_egreso_estudiante_anulado_por
    ON egreso_estudiante (anulado_por);
CREATE INDEX IF NOT EXISTS ix_egreso_estudiante_corregido_por
    ON egreso_estudiante (corregido_por);
CREATE INDEX IF NOT EXISTS ix_egreso_estudiante_estudiante_id
    ON egreso_estudiante (estudiante_id);
CREATE INDEX IF NOT EXISTS ix_egreso_estudiante_registrado_por
    ON egreso_estudiante (registrado_por);
CREATE INDEX IF NOT EXISTS ix_ficha_medica_funcionario_registrado_por
    ON ficha_medica_funcionario (registrado_por);
CREATE INDEX IF NOT EXISTS ix_ficha_salud_funcionario_registrado_por
    ON ficha_salud_funcionario (registrado_por);
CREATE INDEX IF NOT EXISTS ix_ficha_version_escaneo_documento_id
    ON ficha_version (escaneo_documento_id);
CREATE INDEX IF NOT EXISTS ix_ficha_version_escaneo_subido_por
    ON ficha_version (escaneo_subido_por);
CREATE INDEX IF NOT EXISTS ix_ficha_version_firmante_persona_id
    ON ficha_version (firmante_persona_id);
CREATE INDEX IF NOT EXISTS ix_ficha_version_generada_por
    ON ficha_version (generada_por);
CREATE INDEX IF NOT EXISTS ix_ficha_version_pdf_documento_id
    ON ficha_version (pdf_documento_id);
CREATE INDEX IF NOT EXISTS ix_ficha_version_validado_por
    ON ficha_version (validado_por);
CREATE INDEX IF NOT EXISTS ix_funcionario_rol_rol_id
    ON funcionario_rol (rol_id);
CREATE INDEX IF NOT EXISTS ix_matricula_anual_confirmada_por
    ON matricula_anual (confirmada_por);
CREATE INDEX IF NOT EXISTS ix_matricula_anual_creada_por
    ON matricula_anual (creada_por);
CREATE INDEX IF NOT EXISTS ix_matricula_anual_curso_id
    ON matricula_anual (curso_id);
CREATE INDEX IF NOT EXISTS ix_matricula_anual_estudiante_id
    ON matricula_anual (estudiante_id);
CREATE INDEX IF NOT EXISTS ix_matricula_anual_validada_por
    ON matricula_anual (validada_por);
CREATE INDEX IF NOT EXISTS ix_nota_retiro_registrado_por
    ON nota_retiro (registrado_por);
CREATE INDEX IF NOT EXISTS ix_observacion_situacion_familiar_registrado_por
    ON observacion_situacion_familiar (registrado_por);
CREATE INDEX IF NOT EXISTS ix_prescripcion_orden_documento_id
    ON prescripcion (orden_documento_id);
CREATE INDEX IF NOT EXISTS ix_prescripcion_tens_responsable_id
    ON prescripcion (tens_responsable_id);
CREATE INDEX IF NOT EXISTS ix_prescripcion_validada_por
    ON prescripcion (validada_por);
CREATE INDEX IF NOT EXISTS ix_requisito_documental_documento_id
    ON requisito_documental (documento_id);
CREATE INDEX IF NOT EXISTS ix_requisito_documental_registrado_por
    ON requisito_documental (registrado_por);
CREATE INDEX IF NOT EXISTS ix_restriccion_familiar_documento_id
    ON restriccion_familiar (documento_id);
CREATE INDEX IF NOT EXISTS ix_restriccion_familiar_registrada_por
    ON restriccion_familiar (registrada_por);
CREATE INDEX IF NOT EXISTS ix_retiro_autorizado_estudiante_id
    ON retiro_autorizado (estudiante_id);
CREATE INDEX IF NOT EXISTS ix_situacion_medica_respaldo_documento_id
    ON situacion_medica (respaldo_documento_id);

-- Verificación ------------------------------------------------------------
-- Llaves foráneas de mpaz_matricula que siguen sin índice que las cubra.
WITH idx AS (
    SELECT i.indrelid,
           ARRAY(SELECT k FROM unnest(i.indkey::int2[])
                 WITH ORDINALITY u(k, o) WHERE k <> 0 ORDER BY o) AS cols
    FROM pg_index i
    WHERE i.indisvalid AND i.indpred IS NULL AND i.indexprs IS NULL
)
SELECT con.conname AS llave_sin_indice
FROM pg_constraint con
WHERE con.contype = 'f'
  AND con.connamespace = 'mpaz_matricula'::regnamespace
  AND NOT EXISTS (
      SELECT 1 FROM idx
      WHERE idx.indrelid = con.conrelid
        AND idx.cols[1:array_length(con.conkey, 1)] = con.conkey::int2[])
ORDER BY 1;
