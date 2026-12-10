-- =====================================================================
-- MPAZ Web · Matrícula — Paso 39
-- Quién ve el apartado médico y quién ve el judicial.
--
-- Decisión del colegio del 10-12-2026:
--   · Equipo PIE ve el apartado médico (salud y libro de medicación) y
--     sigue sin ver el judicial.
--   · UTP y Dirección ven el apartado médico y el judicial (ya lo tenían;
--     este paso no les cambia nada).
--   · Inspectoría deja de ver el apartado médico y el judicial: se le
--     quitan SALUD, JUDICIAL y MEDICACION. Conserva General, Familia,
--     Retiro, PIE, Autorizaciones y Documentos.
--
-- Sólo lectura: no se agrega escritura a nadie.
-- Re-ejecutable. Ejecutar después del paso 38.
-- =====================================================================

SET search_path = mpaz_matricula, public;

BEGIN;

-- Inspectoría: sin salud, sin judicial y sin libro de medicación.
DELETE FROM rol_permiso p
USING rol r
WHERE p.rol_id = r.id
  AND r.codigo = 'INSPECTORIA'
  AND p.area IN ('SALUD', 'JUDICIAL', 'MEDICACION');

-- Equipo PIE: ve salud y medicación, sólo lectura.
INSERT INTO rol_permiso (rol_id, area, accion)
SELECT r.id, p.area, p.accion
FROM rol r
JOIN (VALUES
    ('EQUIPO_PIE', 'SALUD',      'LEER'),
    ('EQUIPO_PIE', 'MEDICACION', 'LEER')
) AS p(codigo, area, accion) ON p.codigo = r.codigo
ON CONFLICT (rol_id, area, accion) DO NOTHING;

COMMIT;

-- Verificación ------------------------------------------------------------
SELECT r.codigo AS rol, p.area, p.accion
FROM rol_permiso p JOIN rol r ON r.id = p.rol_id
WHERE p.area IN ('SALUD', 'JUDICIAL', 'MEDICACION')
ORDER BY p.area, r.codigo, p.accion;
