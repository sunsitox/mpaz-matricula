-- =====================================================================
-- MPAZ Web · Matrícula — Paso 38
-- Egreso de 8º básico: Dirección también lo maneja y el CSV pide permiso
-- de exportación.
--
-- Decisiones del colegio del 10-12-2026:
--   · Dirección registra, corrige y anula el egreso, además de leerlo
--     (antes sólo leía; el paso 34 lo dejó pendiente).
--   · La descarga del CSV de egresados deja de usar EGRESO:LEER: pide
--     EGRESO:EXPORTAR, como los otros reportes. Secretaría y Dirección
--     la tienen; Inspectoría ve el reporte pero no descarga.
--
-- Con EGRESO:CREAR, Dirección también puede emitir la constancia de
-- egreso, porque el portal usa ese mismo permiso para emitirla.
--
-- Re-ejecutable. Ejecutar después del paso 37.
-- =====================================================================

SET search_path = mpaz_matricula, public;

BEGIN;

INSERT INTO rol_permiso (rol_id, area, accion)
SELECT r.id, p.area, p.accion
FROM rol r
JOIN (VALUES
    ('DIRECCION',   'EGRESO', 'CREAR'),
    ('DIRECCION',   'EGRESO', 'EDITAR'),
    ('SECRETARIA',  'EGRESO', 'EXPORTAR'),
    ('DIRECCION',   'EGRESO', 'EXPORTAR')
) AS p(codigo, area, accion) ON p.codigo = r.codigo
ON CONFLICT (rol_id, area, accion) DO NOTHING;

COMMIT;

-- Verificación ------------------------------------------------------------
SELECT r.codigo AS rol, p.accion
FROM rol_permiso p JOIN rol r ON r.id = p.rol_id
WHERE p.area = 'EGRESO'
ORDER BY r.codigo, p.accion;
