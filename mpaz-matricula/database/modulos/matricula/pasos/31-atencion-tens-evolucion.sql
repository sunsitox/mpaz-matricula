-- =====================================================================
-- MPAZ Web · Matrícula — Paso 31
-- TENS: atención/evolución tipo libro (fecha, alumno, motivo, tratamiento).
--
-- Es el libro de enfermería en la base: el TENS anota fecha, qué alumno
-- llegó, por qué motivo y qué tratamiento aplicó. Solo-inserción (una
-- corrección es una fila nueva) y solo un TENS activo registra.
-- No exige prescripción ni autorización: cubre curaciones, controles,
-- malestares y demás atenciones fuera de la medicación (paso 01/MAT-05).
--
-- Re-ejecutable. No toca datos. Ejecutar después del paso 30.
-- =====================================================================

BEGIN;

CREATE TABLE IF NOT EXISTS mpaz_matricula.atencion_tens (
    id             INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    estudiante_id  INTEGER NOT NULL REFERENCES mpaz_matricula.estudiante(id),
    atendido_en    TIMESTAMPTZ NOT NULL,
    motivo         TEXT NOT NULL CHECK (char_length(btrim(motivo)) > 0),
    tratamiento    TEXT NOT NULL CHECK (char_length(btrim(tratamiento)) > 0),
    tens_id        INTEGER NOT NULL REFERENCES mpaz_matricula.funcionario(id),
    registrado_en  TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS ix_atencion_tens_estudiante
    ON mpaz_matricula.atencion_tens (estudiante_id, atendido_en DESC);

-- Solo un TENS activo registra atenciones (mismo criterio que MAT-05).
CREATE OR REPLACE FUNCTION mpaz_matricula.fn_validar_atencion_tens() RETURNS TRIGGER
LANGUAGE plpgsql AS $$
DECLARE
    dia DATE := (NEW.atendido_en AT TIME ZONE 'America/Santiago')::DATE;
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM mpaz_matricula.funcionario_rol fr
        JOIN mpaz_matricula.rol r ON r.id = fr.rol_id
        JOIN mpaz_matricula.funcionario f ON f.id = fr.funcionario_id
        WHERE fr.funcionario_id = NEW.tens_id AND r.codigo = 'TENS'
          AND f.activo AND (fr.hasta IS NULL OR fr.hasta >= dia)) THEN
        RAISE EXCEPTION 'Solo un funcionario con rol TENS activo puede registrar atenciones'
            USING ERRCODE = 'insufficient_privilege';
    END IF;
    RETURN NEW;
END $$;

DROP TRIGGER IF EXISTS trg_atencion_tens_validar ON mpaz_matricula.atencion_tens;
CREATE TRIGGER trg_atencion_tens_validar BEFORE INSERT ON mpaz_matricula.atencion_tens
    FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_validar_atencion_tens();

DROP TRIGGER IF EXISTS trg_atencion_tens_solo_insercion ON mpaz_matricula.atencion_tens;
CREATE TRIGGER trg_atencion_tens_solo_insercion BEFORE UPDATE OR DELETE ON mpaz_matricula.atencion_tens
    FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_solo_insercion();

-- La tabla nueva no hereda los GRANT de 04-privilegios-aplicacion.sql.
-- En Neon no existe mpaz_app: se omite sin error.
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'mpaz_app') THEN
        EXECUTE 'GRANT SELECT, INSERT ON TABLE mpaz_matricula.atencion_tens TO mpaz_app';
    END IF;
END $$;

COMMIT;
