-- =====================================================================
-- MPAZ Web · Matrícula — Paso 33
-- Egreso de 8º básico: corrección y anulación.
--
-- El registro del egreso puede quedar mal: se apretó el botón por error o el
-- año no corresponde. En vez de borrar la fila, se anula o se corrige con
-- motivo, fecha y funcionario responsable, y la fila se conserva.
--
-- Con la anulación el estudiante puede volver a tener un egreso vigente: el
-- índice único pasa a exigir un solo egreso SIN anular por estudiante.
--
-- Re-ejecutable. No borra datos. Ejecutar después del paso 32.
-- =====================================================================

BEGIN;

ALTER TABLE mpaz_matricula.egreso_estudiante
    ADD COLUMN IF NOT EXISTS anulado_en       TIMESTAMPTZ,
    ADD COLUMN IF NOT EXISTS anulado_por      INTEGER REFERENCES mpaz_matricula.funcionario(id),
    ADD COLUMN IF NOT EXISTS motivo_anulacion TEXT,
    ADD COLUMN IF NOT EXISTS corregido_en     TIMESTAMPTZ,
    ADD COLUMN IF NOT EXISTS corregido_por    INTEGER REFERENCES mpaz_matricula.funcionario(id),
    ADD COLUMN IF NOT EXISTS motivo_correccion TEXT;

-- La anulación siempre deja responsable y motivo.
ALTER TABLE mpaz_matricula.egreso_estudiante
    DROP CONSTRAINT IF EXISTS ck_egreso_anulacion;

ALTER TABLE mpaz_matricula.egreso_estudiante
    ADD CONSTRAINT ck_egreso_anulacion
    CHECK (anulado_en IS NULL
           OR (anulado_por IS NOT NULL AND char_length(btrim(coalesce(motivo_anulacion, ''))) > 0));

-- Un solo egreso vigente por estudiante; los anulados quedan como historial.
ALTER TABLE mpaz_matricula.egreso_estudiante
    DROP CONSTRAINT IF EXISTS egreso_estudiante_estudiante_id_key;

CREATE UNIQUE INDEX IF NOT EXISTS ux_egreso_estudiante_vigente
    ON mpaz_matricula.egreso_estudiante (estudiante_id)
    WHERE anulado_en IS NULL;

-- La tabla nueva no hereda los GRANT de 04-privilegios-aplicacion.sql.
-- En Neon no existe mpaz_app: se omite sin error.
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'mpaz_app') THEN
        EXECUTE 'GRANT UPDATE ON TABLE mpaz_matricula.egreso_estudiante TO mpaz_app';
    END IF;
END $$;

COMMIT;
