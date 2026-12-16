-- =====================================================================
-- MPAZ Web · Matrícula 2027 — Personas autorizadas a retirar por nombre
-- 16-12-2026
--
-- La ficha pide el nombre de la persona autorizada (por ejemplo, el
-- conductor de un furgón escolar) en lugar del RUN. Los registros que ya
-- existen conservan su identificador sin cambios.
--
-- Re-ejecutable. Aplicar con respaldo previo en la base del colegio.
-- =====================================================================

BEGIN;
SET LOCAL search_path TO mpaz_matricula, public;

-- El identificador deja de ser obligatorio: queda null cuando la persona
-- se registra solo por nombre. El índice único admite varios NULL por
-- estudiante.
ALTER TABLE retiro_autorizado ALTER COLUMN identificador DROP NOT NULL;

COMMIT;
