-- =====================================================================
-- MPAZ Web · Matrícula — Paso 41
-- Inspectoría descarga el CSV de egresados.
--
-- El paso 38 dejó la descarga del CSV con EGRESO:EXPORTAR y se la dio a
-- Secretaría y Dirección. El colegio pidió que Inspectoría también pueda
-- bajar el archivo: se le agrega EGRESO:EXPORTAR. Sigue sin poder editar
-- egresos fuera de lo que ya tenía (CREAR/EDITAR) y no gana otros permisos.
--
-- Re-ejecutable. Ejecutar después del paso 40.
-- =====================================================================

SET search_path = mpaz_matricula, public;

BEGIN;

INSERT INTO rol_permiso (rol_id, area, accion)
SELECT r.id, 'EGRESO', 'EXPORTAR'
FROM rol r
WHERE r.codigo = 'INSPECTORIA'
ON CONFLICT (rol_id, area, accion) DO NOTHING;

COMMIT;

-- Verificación ------------------------------------------------------------
SELECT r.codigo AS rol, p.accion
FROM rol_permiso p JOIN rol r ON r.id = p.rol_id
WHERE p.area = 'EGRESO'
ORDER BY r.codigo, p.accion;
