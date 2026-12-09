-- =====================================================================
-- MPAZ Web · Matrícula — Paso 34
-- Egreso de 8º básico: permiso propio y auditoría en la tabla.
--
-- Antes, registrar, corregir y anular el egreso usaba los permisos
-- generales de Secretaría e Inspectoría, y la tabla no escribía en
-- historial_cambios. Este paso agrega:
--   · el área EGRESO, para decidir por sí sola quién maneja el egreso;
--   · SECRETARIA e INSPECTORIA registran, corrigen y anulan;
--   · DIRECCION sólo consulta (su permiso de escritura queda pendiente de
--     decisión del colegio);
--   · el trigger de auditoría de la tabla, como el resto del expediente.
--
-- Re-ejecutable. Ejecutar después del paso 33.
-- =====================================================================

SET search_path = mpaz_matricula, public;

BEGIN;

-- Área nueva en el CHECK de rol_permiso (sin tocar las demás áreas).
ALTER TABLE rol_permiso DROP CONSTRAINT IF EXISTS rol_permiso_area_check;
ALTER TABLE rol_permiso ADD CONSTRAINT rol_permiso_area_check CHECK (area IN (
    'GENERAL', 'FAMILIA', 'RETIRO', 'SALUD', 'PIE', 'JUDICIAL',
    'AUTORIZACIONES', 'MEDICACION', 'DOCUMENTOS', 'AUDITORIA', 'ADMIN',
    'SITUACION_FAMILIAR', 'EGRESO'));

INSERT INTO rol_permiso (rol_id, area, accion)
SELECT r.id, p.area, p.accion
FROM rol r
JOIN (VALUES
    ('SECRETARIA',  'EGRESO', 'LEER'),
    ('SECRETARIA',  'EGRESO', 'CREAR'),
    ('SECRETARIA',  'EGRESO', 'EDITAR'),
    ('INSPECTORIA', 'EGRESO', 'LEER'),
    ('INSPECTORIA', 'EGRESO', 'CREAR'),
    ('INSPECTORIA', 'EGRESO', 'EDITAR'),
    ('DIRECCION',   'EGRESO', 'LEER')
) AS p(codigo, area, accion) ON p.codigo = r.codigo
ON CONFLICT (rol_id, area, accion) DO NOTHING;

COMMIT;

-- Auditoría de la tabla: quién registró, corrigió o anuló cada egreso.
DROP TRIGGER IF EXISTS trg_egreso_estudiante_auditoria ON mpaz_matricula.egreso_estudiante;
CREATE TRIGGER trg_egreso_estudiante_auditoria
    AFTER INSERT OR UPDATE OR DELETE ON mpaz_matricula.egreso_estudiante
    FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();

-- Verificación ------------------------------------------------------------
SELECT r.codigo AS rol, p.accion
FROM rol_permiso p JOIN rol r ON r.id = p.rol_id
WHERE p.area = 'EGRESO'
ORDER BY r.codigo, p.accion;

SELECT count(*) AS egresos FROM egreso_estudiante;
