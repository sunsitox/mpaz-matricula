-- =====================================================================
-- MPAZ · Paso 22 — Conservación: poda de alerta_revision a 12 meses
--
-- Decisiones 13 y 14: la constancia académica es permanente y el
-- expediente se conserva la matrícula vigente + 5 años; solo se poda el
-- resumen técnico de alertas (alerta_revision) con más de 12 meses, una
-- vez al año. La poda la ejecuta el proceso programado
-- (AlertasProgramadas), por eso el rol de la aplicación necesita DELETE
-- en esta tabla y nada más.
-- Idempotente.
-- =====================================================================

SET search_path = mpaz_matricula, public;

DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'mpaz_app') THEN
        EXECUTE 'GRANT DELETE ON TABLE alerta_revision TO mpaz_app';
    END IF;
END
$$;

COMMENT ON TABLE alerta_revision IS
    'Resumen periódico de v_alertas_vencimiento escrito por el proceso programado MAT-17. Se conserva 12 meses (decisiones 13 y 14); la constancia académica y el expediente no se podan.';

SELECT count(*) AS revisiones_conservadas
FROM alerta_revision
WHERE revisada_en >= now() - interval '12 months';
