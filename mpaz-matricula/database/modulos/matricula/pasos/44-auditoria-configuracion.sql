-- =====================================================================
-- MPAZ Web · Matrícula — Paso 44
-- Auditoría de las tablas de configuración que no la tenían.
--
-- Hasta aquí, un cambio de permisos no dejaba rastro: se podía agregar o
-- quitar una acción a un rol editando `rol_permiso` y en el historial no
-- aparecía nada. El paso 37 dejó esas tablas sin auditar a propósito porque
-- "se modifican con scripts versionados"; en la práctica el script se
-- ejecuta en la base equivocada, se repite mal o alguien lo corre a mano, y
-- después nadie puede decir cuándo cambió el acceso de un rol.
--
-- Este paso audita tres tablas de configuración:
--   · rol          — nombre y código del rol;
--   · rol_permiso  — qué puede hacer cada rol (la matriz de permisos);
--   · anio_escolar — qué año abre matrícula y su periodo.
--
-- Quedan sin auditar, a propósito:
--   · curso y comuna        — catálogos que cargan los scripts de instalación;
--   · folio_secuencia       — contador interno del folio de la ficha;
--   · alerta_revision       — tabla derivada, recalculada cada 15 minutos;
--   · import_carga_2026     — tabla de la carga inicial, fuera del esquema vivo;
--   · las tablas AspNet*    — las administra Identity y se revisan por otra vía.
--
-- Los triggers usan fn_auditar_cambio_config(): rol tiene id, pero
-- rol_permiso (clave rol_id + area + accion) y anio_escolar (clave anio) no
-- tienen columna id. fn_auditar_cambio() guarda registro_id = id y falla en
-- esas dos tablas; esta función toma id, rol_id o anio como registro_id.
-- Toman el funcionario responsable de app.funcionario_id, que publica la
-- aplicación en la misma transacción. Si el cambio lo hace una persona con
-- psql, la fila queda sin funcionario: la fecha y los valores anteriores
-- igual se guardan.
--
-- Aditivo e idempotente. Se puede aplicar sobre una base ya instalada.
-- Antes de aplicarlo, tome un respaldo de la base (o al menos de las tres
-- tablas). Ejecutar como el dueño del esquema.
-- =====================================================================

SET search_path TO mpaz_matricula, public;

CREATE OR REPLACE FUNCTION fn_auditar_cambio_config() RETURNS TRIGGER
LANGUAGE plpgsql
SET search_path TO 'mpaz_matricula', 'public'
AS $$
DECLARE
    v_func INTEGER := NULLIF(current_setting('app.funcionario_id', TRUE), '')::INTEGER;
    v_fila JSONB;
    v_clave BIGINT;
BEGIN
    IF TG_OP = 'DELETE' THEN
        v_fila := to_jsonb(OLD);
    ELSE
        v_fila := to_jsonb(NEW);
    END IF;

    v_clave := COALESCE(
        (v_fila ->> 'id')::BIGINT,
        (v_fila ->> 'rol_id')::BIGINT,
        (v_fila ->> 'anio')::BIGINT);

    INSERT INTO historial_cambios (tabla, registro_id, accion,
                                   datos_anteriores, datos_nuevos, funcionario_id)
    VALUES (TG_TABLE_NAME, v_clave, TG_OP,
            CASE WHEN TG_OP <> 'INSERT' THEN to_jsonb(OLD) END,
            CASE WHEN TG_OP <> 'DELETE' THEN to_jsonb(NEW) END,
            v_func);

    RETURN NULL;
END $$;

-- rol ---------------------------------------------------------------------
CREATE OR REPLACE TRIGGER trg_rol_auditoria
    AFTER INSERT OR UPDATE OR DELETE ON rol
    FOR EACH ROW EXECUTE FUNCTION fn_auditar_cambio_config();

-- rol_permiso -------------------------------------------------------------
CREATE OR REPLACE TRIGGER trg_rol_permiso_auditoria
    AFTER INSERT OR UPDATE OR DELETE ON rol_permiso
    FOR EACH ROW EXECUTE FUNCTION fn_auditar_cambio_config();

-- anio_escolar ------------------------------------------------------------
CREATE OR REPLACE TRIGGER trg_anio_escolar_auditoria
    AFTER INSERT OR UPDATE OR DELETE ON anio_escolar
    FOR EACH ROW EXECUTE FUNCTION fn_auditar_cambio_config();

-- Comentario de la salida al baño -----------------------------------------
-- La columna es de MAT-03 (ficha del alumno), no de MAT-05 (medicación).
-- Se corrige aquí para no agregar otro paso solo por un comentario.
COMMENT ON COLUMN antecedente_salud.sale_al_bano
    IS '¿Requiere salir al baño durante la jornada? (ficha, MAT-03)';

-- Verificación ------------------------------------------------------------
-- Debe devolver las tres filas con su trigger, y ninguna tabla de la lista de
-- "queda sin auditar" de arriba.
SELECT c.relname AS tabla,
       t.tgname AS disparador
FROM pg_trigger t
JOIN pg_class c ON c.oid = t.tgrelid
JOIN pg_namespace n ON n.oid = c.relnamespace
WHERE n.nspname = 'mpaz_matricula'
  AND NOT t.tgisinternal
  AND c.relname IN ('rol', 'rol_permiso', 'anio_escolar')
ORDER BY 1;

-- Cómo se comprueba que funciona (después de aplicarlo):
--   UPDATE mpaz_matricula.rol SET nombre = nombre WHERE codigo = 'TENS';
--   SELECT tabla, accion, cambiado_en FROM mpaz_matricula.historial_cambios
--   ORDER BY id DESC LIMIT 1;
-- La fila debe decir tabla = 'rol' y accion = 'UPDATE'. Es un cambio inocuo
-- (escribe el mismo valor) y deja una fila de auditoría; hágalo en una base
-- de prueba, no en producción.
