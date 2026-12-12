-- MPAZ Web · Matrícula — Paso 42
-- Cada corrección del libro TENS conserva la versión previa.
-- Ejecutar después del paso 41. Reejecutable.

BEGIN;

ALTER TABLE mpaz_matricula.atencion_tens
    ADD COLUMN IF NOT EXISTS corrige_id INTEGER REFERENCES mpaz_matricula.atencion_tens(id);

-- Solo puede existir una corrección directa de cada versión.
CREATE UNIQUE INDEX IF NOT EXISTS ux_atencion_tens_corrige
    ON mpaz_matricula.atencion_tens (corrige_id) WHERE corrige_id IS NOT NULL;

COMMENT ON COLUMN mpaz_matricula.atencion_tens.corrige_id IS
    'Versión anterior de una atención corregida; NULL para el registro original.';

CREATE OR REPLACE FUNCTION mpaz_matricula.fn_validar_correccion_atencion_tens() RETURNS TRIGGER
LANGUAGE plpgsql AS $$
DECLARE
    hoy DATE := (now() AT TIME ZONE 'America/Santiago')::DATE;
BEGIN
    IF current_setting('app.funcionario_id', true) IS DISTINCT FROM NEW.tens_id::text
       OR NOT EXISTS (
           SELECT 1 FROM mpaz_matricula.atencion_tens anterior
           WHERE anterior.id = NEW.corrige_id
             AND anterior.estudiante_id = NEW.estudiante_id
             AND anterior.tens_id = NEW.tens_id
             AND anterior.atendido_en = NEW.atendido_en
       )
       OR NOT EXISTS (
           SELECT 1 FROM mpaz_matricula.funcionario_rol fr
           JOIN mpaz_matricula.rol r ON r.id = fr.rol_id
           JOIN mpaz_matricula.funcionario f ON f.id = fr.funcionario_id
           WHERE f.id = NEW.tens_id AND r.codigo = 'TENS' AND f.activo
             AND fr.desde <= hoy AND (fr.hasta IS NULL OR fr.hasta >= hoy)
       ) THEN
        RAISE EXCEPTION 'Solo el TENS activo que registró la atención puede corregirla'
            USING ERRCODE = 'insufficient_privilege';
    END IF;
    RETURN NEW;
END $$;

DROP TRIGGER IF EXISTS trg_atencion_tens_validar_correccion ON mpaz_matricula.atencion_tens;
CREATE TRIGGER trg_atencion_tens_validar_correccion
    BEFORE INSERT ON mpaz_matricula.atencion_tens
    FOR EACH ROW WHEN (NEW.corrige_id IS NOT NULL)
    EXECUTE FUNCTION mpaz_matricula.fn_validar_correccion_atencion_tens();

COMMIT;
