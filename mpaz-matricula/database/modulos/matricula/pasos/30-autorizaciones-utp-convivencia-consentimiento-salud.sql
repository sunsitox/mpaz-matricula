-- =====================================================================
-- MPAZ Web · Matrícula 2027 — Paso 30
-- Convivencia: consentimiento médico adolescente (consultorio, 5° a 8° básico)
-- + UTP y Convivencia pueden editar Autorizaciones del apoderado.
--
-- - Nuevo tipo documento 'CONSENTIMIENTO_SALUD' (sensibilidad SALUD):
--   consentimiento médico adolescente de consultorio (5° a 8° básico).
--   Lo sube quien tenga DOCUMENTOS:CREAR + SALUD (hoy SECRETARIA);
--   UTP lo ve (tiene SALUD:LEER), CONVIVENCIA no (sin SALUD:LEER).
-- - UTP y CONVIVENCIA: AUTORIZACIONES:EDITAR (revocar autorización
--   otorgada del apoderado con motivo; se conserva firma/fecha).
--   No se les da CREAR/VALIDAR ni edición de otras áreas.
--
-- Re-ejecutable. No toca datos. Ejecutar después del paso 29.
-- =====================================================================

BEGIN;

-- UTP y Convivencia: editar autorizaciones del apoderado.
INSERT INTO mpaz_matricula.rol_permiso (rol_id, area, accion)
SELECT r.id, p.area, p.accion
FROM mpaz_matricula.rol r
JOIN (VALUES
    ('UTP', 'AUTORIZACIONES', 'EDITAR'),
    ('CONVIVENCIA', 'AUTORIZACIONES', 'EDITAR')
) AS p(codigo, area, accion) ON p.codigo = r.codigo
ON CONFLICT (rol_id, area, accion) DO NOTHING;

-- Nuevo tipo de documento: consentimiento de salud adolescente.
ALTER TABLE mpaz_matricula.documento
    DROP CONSTRAINT IF EXISTS documento_tipo_check;
ALTER TABLE mpaz_matricula.documento
    ADD CONSTRAINT documento_tipo_check
    CHECK (tipo IN (
        'FICHA_PDF', 'FICHA_FIRMADA', 'ANEXO_FIRMADO',
        'CEDULA_IDENTIDAD', 'CERTIFICADO_NACIMIENTO', 'PODER_TERCERO',
        'ORDEN_MEDICA', 'RESPALDO_SALUD', 'CONSENTIMIENTO_SALUD',
        'CERTIFICADO_PIE', 'DOCUMENTO_JUDICIAL', 'OTRO'));

ALTER TABLE mpaz_matricula.documento
    DROP CONSTRAINT IF EXISTS ck_documento_sensibilidad;
ALTER TABLE mpaz_matricula.documento
    ADD CONSTRAINT ck_documento_sensibilidad CHECK (
        CASE tipo
            WHEN 'ORDEN_MEDICA'       THEN sensibilidad = 'SALUD'
            WHEN 'RESPALDO_SALUD'     THEN sensibilidad = 'SALUD'
            WHEN 'CONSENTIMIENTO_SALUD' THEN sensibilidad = 'SALUD'
            WHEN 'CERTIFICADO_PIE'    THEN sensibilidad = 'PIE'
            WHEN 'DOCUMENTO_JUDICIAL' THEN sensibilidad = 'JUDICIAL'
            ELSE TRUE
        END);

ALTER TABLE mpaz_matricula.requisito_documental
    DROP CONSTRAINT IF EXISTS requisito_documental_tipo_documento_check;
ALTER TABLE mpaz_matricula.requisito_documental
    ADD CONSTRAINT requisito_documental_tipo_documento_check
    CHECK (tipo_documento IN (
        'CEDULA_IDENTIDAD', 'CERTIFICADO_NACIMIENTO', 'PODER_TERCERO',
        'ORDEN_MEDICA', 'RESPALDO_SALUD', 'CONSENTIMIENTO_SALUD',
        'CERTIFICADO_PIE', 'DOCUMENTO_JUDICIAL', 'OTRO'));

COMMIT;
