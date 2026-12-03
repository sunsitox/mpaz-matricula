-- Autoriza el tipo PIE para profesionales no pedagogos.
-- Aplicar manualmente antes de usar la nueva autorización. No cambia datos existentes.
BEGIN;

ALTER TABLE mpaz_matricula.plantilla_autorizacion
    DROP CONSTRAINT IF EXISTS plantilla_autorizacion_tipo_check;
ALTER TABLE mpaz_matricula.plantilla_autorizacion
    ADD CONSTRAINT plantilla_autorizacion_tipo_check
    CHECK (tipo IN ('IMAGEN', 'CONVIVENCIA', 'MEDICACION', 'PIE'));

ALTER TABLE mpaz_matricula.autorizacion
    DROP CONSTRAINT IF EXISTS autorizacion_tipo_check;
ALTER TABLE mpaz_matricula.autorizacion
    ADD CONSTRAINT autorizacion_tipo_check
    CHECK (tipo IN ('IMAGEN', 'CONVIVENCIA', 'MEDICACION', 'PIE'));

CREATE UNIQUE INDEX IF NOT EXISTS uk_autorizacion_pie_otorgada
    ON mpaz_matricula.autorizacion (estudiante_id, tipo)
    WHERE estado = 'OTORGADA' AND tipo = 'PIE';

COMMIT;
