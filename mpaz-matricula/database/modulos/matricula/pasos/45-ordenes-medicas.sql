-- =====================================================================
-- MPAZ Web · Matrícula 2027 — Órdenes médicas (MAT-05)
-- 14-12-2026
--
-- El colegio decidió el reparto de tareas: el TENS carga la orden médica
-- con MEDICACION:CREAR y Dirección la valida con MEDICACION:VALIDAR. Quien
-- carga la orden no puede validarla; el portal lo comprueba y este paso no
-- concede ninguno de los dos permisos a una sola persona.
--
-- Además, el escaneo de la orden pasa a ser opcional: el portal guarda los
-- datos y el papel puede llegar después. Si se adjunta, se guarda como
-- documento ORDEN_MEDICA con sensibilidad SALUD.
--
-- Re-ejecutable. Aplicar con respaldo previo en Neon y en la base del
-- colegio.
-- =====================================================================

BEGIN;
SET LOCAL search_path TO mpaz_matricula, public;

-- 1) El escaneo de la orden deja de ser obligatorio.
ALTER TABLE prescripcion ALTER COLUMN orden_documento_id DROP NOT NULL;

-- 2) Dirección valida la orden médica.
INSERT INTO rol_permiso (rol_id, area, accion)
SELECT r.id, 'MEDICACION', 'VALIDAR'
FROM rol r
WHERE r.codigo = 'DIRECCION'
ON CONFLICT (rol_id, area, accion) DO NOTHING;

-- 3) El TENS deja de validar: carga la orden y registra la dosis. Ninguna
--    acción del portal usaba este permiso (no había pantalla).
DELETE FROM rol_permiso rp
USING rol r
WHERE rp.rol_id = r.id
  AND r.codigo = 'TENS'
  AND rp.area = 'MEDICACION'
  AND rp.accion = 'VALIDAR';

COMMIT;
