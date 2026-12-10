-- =====================================================================
-- MPAZ Web · Matrícula — Instalación 12 (copia del paso 37)
-- Auditoría en cuatro tablas con datos sensibles que no la tenían.
--
-- Revisión del esquema en producción (10-12-2026): siete tablas no
-- escribían en historial_cambios. Este paso cubre las cuatro que guardan
-- información de personas:
--   · ficha_medica_funcionario   — licencias y exámenes del personal;
--   · nota_retiro                — órdenes de alejamiento y retiros;
--   · observacion_situacion_familiar — situación familiar del alumno;
--   · certificado_emitido        — quién emitió y quién anuló cada
--                                  certificado (mismo trato que
--                                  constancia_egreso, paso 35).
--
-- Quedan sin auditar, a propósito:
--   · alerta_revision — tabla derivada, recalculada por el portal; una
--     fila de auditoría por cada recálculo sólo llenaría el historial.
--   · rol y rol_permiso — catálogo de permisos. Se modifica con estos
--     scripts SQL, que ya quedan versionados en el repositorio; el portal
--     no lo edita.
--
-- El trigger usa fn_auditar_cambio(), que toma el funcionario responsable
-- desde app.funcionario_id (lo publica EscrituraAuditada en la misma
-- transacción). Idempotente. Ejecutar después del paso 36.
-- =====================================================================

SET search_path = mpaz_matricula, public;

DROP TRIGGER IF EXISTS trg_ficha_medica_funcionario_auditoria
    ON mpaz_matricula.ficha_medica_funcionario;
CREATE TRIGGER trg_ficha_medica_funcionario_auditoria
    AFTER INSERT OR UPDATE OR DELETE ON mpaz_matricula.ficha_medica_funcionario
    FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();

DROP TRIGGER IF EXISTS trg_nota_retiro_auditoria
    ON mpaz_matricula.nota_retiro;
CREATE TRIGGER trg_nota_retiro_auditoria
    AFTER INSERT OR UPDATE OR DELETE ON mpaz_matricula.nota_retiro
    FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();

DROP TRIGGER IF EXISTS trg_observacion_situacion_familiar_auditoria
    ON mpaz_matricula.observacion_situacion_familiar;
CREATE TRIGGER trg_observacion_situacion_familiar_auditoria
    AFTER INSERT OR UPDATE OR DELETE ON mpaz_matricula.observacion_situacion_familiar
    FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();

DROP TRIGGER IF EXISTS trg_certificado_emitido_auditoria
    ON mpaz_matricula.certificado_emitido;
CREATE TRIGGER trg_certificado_emitido_auditoria
    AFTER INSERT OR UPDATE OR DELETE ON mpaz_matricula.certificado_emitido
    FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();

-- Verificación ------------------------------------------------------------
-- Tablas con datos de personas que siguen sin trigger de auditoría.
SELECT c.relname AS tabla_sin_auditoria
FROM pg_class c
JOIN pg_namespace n ON n.oid = c.relnamespace
WHERE n.nspname = 'mpaz_matricula' AND c.relkind = 'r'
  AND c.relname IN ('ficha_medica_funcionario', 'nota_retiro',
                    'observacion_situacion_familiar', 'certificado_emitido')
  AND NOT EXISTS (
      SELECT 1 FROM pg_trigger t
      WHERE t.tgrelid = c.oid AND NOT t.tgisinternal)
ORDER BY 1;
