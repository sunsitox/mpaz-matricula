-- =====================================================================
-- MPAZ Web · Matrícula — Paso 35
-- Constancia de egreso de 8º básico.
--
-- Un egresado no puede obtener certificado de alumno regular: ese
-- certificado exige matrícula del año activo. Esta tabla registra cada
-- constancia de egreso emitida, con folio único y su firmante, igual que
-- certificado_emitido (paso 08).
--
-- El texto y la firma oficiales los define Dirección. Mientras no estén
-- definidos, el PDF sale marcado como provisional y la fila lo registra
-- en la columna `provisional`.
--
-- Re-ejecutable. Ejecutar después del paso 34.
-- =====================================================================

SET search_path = mpaz_matricula, public;

BEGIN;

CREATE TABLE IF NOT EXISTS constancia_egreso (
    id              INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    folio           TEXT NOT NULL UNIQUE,
    egreso_id       INTEGER NOT NULL REFERENCES egreso_estudiante(id),
    estudiante_id   INTEGER NOT NULL REFERENCES estudiante(id),
    -- Año escolar en que terminó 8º básico.
    anio            SMALLINT NOT NULL,
    emitido_por     INTEGER REFERENCES funcionario(id),
    emitido_en      TIMESTAMPTZ NOT NULL DEFAULT now(),
    firmante_nombre VARCHAR(150),
    firmante_cargo  VARCHAR(120),
    -- TRUE = texto y firma todavía no aprobados por Dirección.
    provisional     BOOLEAN NOT NULL DEFAULT TRUE,
    anulado_en      TIMESTAMPTZ,
    anulado_por     INTEGER REFERENCES funcionario(id)
);

CREATE INDEX IF NOT EXISTS ix_constancia_egreso_estudiante
    ON constancia_egreso (estudiante_id, anio);

-- Auditoría de emisión: quién emitió cada constancia.
DROP TRIGGER IF EXISTS trg_constancia_egreso_auditoria ON mpaz_matricula.constancia_egreso;
CREATE TRIGGER trg_constancia_egreso_auditoria
    AFTER INSERT OR UPDATE OR DELETE ON mpaz_matricula.constancia_egreso
    FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();

-- La tabla nueva no hereda los GRANT de 04-privilegios-aplicacion.sql.
-- En Neon no existe mpaz_app: se omite sin error.
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'mpaz_app') THEN
        EXECUTE 'GRANT SELECT, INSERT ON TABLE mpaz_matricula.constancia_egreso TO mpaz_app';
    END IF;
END $$;

COMMIT;

SELECT count(*) AS constancias FROM constancia_egreso;
