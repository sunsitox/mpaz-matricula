-- =====================================================================
-- MPAZ Web · Matrícula — Paso 32
-- Egreso de 8º básico: deja el registro formal del egreso.
--
-- Antes el egreso sólo se derivaba de la última matrícula y no quedaba
-- constancia de cuándo se decidió ni de quién lo registró. Esta tabla fija
-- el año escolar en que el estudiante terminó 8º básico (el último nivel
-- del colegio), la fecha del registro y el funcionario responsable.
--
-- Una fila por estudiante. Sólo-inserción: una corrección debe acordarse
-- con Dirección antes de tocar el registro.
--
-- Re-ejecutable. No toca datos. Ejecutar después del paso 31.
-- =====================================================================

BEGIN;

CREATE TABLE IF NOT EXISTS mpaz_matricula.egreso_estudiante (
    id             INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    estudiante_id  INTEGER NOT NULL UNIQUE REFERENCES mpaz_matricula.estudiante(id),
    -- Año escolar en que terminó 8º básico (el de su última matrícula).
    anio           SMALLINT NOT NULL CHECK (anio BETWEEN 2000 AND 2200),
    registrado_en  TIMESTAMPTZ NOT NULL DEFAULT now(),
    registrado_por INTEGER NOT NULL REFERENCES mpaz_matricula.funcionario(id),
    observacion    TEXT
);

-- La tabla nueva no hereda los GRANT de 04-privilegios-aplicacion.sql.
-- En Neon no existe mpaz_app: se omite sin error.
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'mpaz_app') THEN
        EXECUTE 'GRANT SELECT, INSERT ON TABLE mpaz_matricula.egreso_estudiante TO mpaz_app';
    END IF;
END $$;

COMMIT;
