-- =====================================================================
-- MPAZ Web · Matrícula — Paso 40
-- Corrección del paso 39: Equipo PIE ve salud, no el libro de medicación.
--
-- El colegio precisó el 10-12-2026 que el Equipo PIE entra al apartado de
-- salud (ficha y antecedentes) y no al libro de medicación del TENS. Este
-- paso le quita MEDICACION:LEER y deja SALUD:LEER como está.
--
-- No cambia nada más: UTP y Dirección siguen viendo salud, medicación y
-- judicial; Inspectoría sigue sin ver ninguna de las tres.
--
-- Re-ejecutable. Ejecutar después del paso 39.
-- =====================================================================

SET search_path = mpaz_matricula, public;

BEGIN;

DELETE FROM rol_permiso p
USING rol r
WHERE p.rol_id = r.id
  AND r.codigo = 'EQUIPO_PIE'
  AND p.area = 'MEDICACION';

COMMIT;

-- Verificación ------------------------------------------------------------
SELECT r.codigo AS rol, p.area, p.accion
FROM rol_permiso p JOIN rol r ON r.id = p.rol_id
WHERE p.area IN ('SALUD', 'JUDICIAL', 'MEDICACION')
ORDER BY p.area, r.codigo, p.accion;
