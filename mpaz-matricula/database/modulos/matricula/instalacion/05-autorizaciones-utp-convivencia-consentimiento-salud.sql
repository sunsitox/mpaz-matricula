-- =====================================================================
-- MPAZ Web · Instalación — Paso 30 consolidado
-- UTP/Convivencia editan Autorizaciones + CONSENTIMIENTO_SALUD (5° a 8°).
-- Solo para bases nuevas: replica modulos/matricula/pasos/30-...sql.
-- No ejecutar sobre una instalación que ya aplicó los pasos 01-30.
-- =====================================================================

BEGIN;

INSERT INTO mpaz_matricula.rol_permiso (rol_id, area, accion)
SELECT r.id, p.area, p.accion
FROM mpaz_matricula.rol r
JOIN (VALUES
    ('UTP', 'AUTORIZACIONES', 'EDITAR'),
    ('CONVIVENCIA', 'AUTORIZACIONES', 'EDITAR')
) AS p(codigo, area, accion) ON p.codigo = r.codigo
ON CONFLICT (rol_id, area, accion) DO NOTHING;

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
