--
-- PostgreSQL database dump
--

\restrict emcGS6fNhWopKNCeFVbehOT5JtdDQoZcGbLy6btdOiMzjovwNm4pJSSD7d9qPn3

-- Dumped from database version 18.7 (1a43115)
-- Dumped by pg_dump version 18.7 (Ubuntu 18.7-1.pgdg24.04+5)

SET statement_timeout = 0;
SET lock_timeout = 0;
SET idle_in_transaction_session_timeout = 0;
SET transaction_timeout = 0;
SET client_encoding = 'UTF8';
SET standard_conforming_strings = on;
SELECT pg_catalog.set_config('search_path', '', false);
SET check_function_bodies = false;
SET xmloption = content;
SET client_min_messages = warning;
SET row_security = off;

--
-- Name: mpaz_matricula; Type: SCHEMA; Schema: -; Owner: -
--

CREATE SCHEMA mpaz_matricula;


--
-- Name: fn_actualizar_version(); Type: FUNCTION; Schema: mpaz_matricula; Owner: -
--

CREATE FUNCTION mpaz_matricula.fn_actualizar_version() RETURNS trigger
    LANGUAGE plpgsql
    SET search_path TO 'mpaz_matricula', 'public'
    AS $$
BEGIN
    NEW.version    := OLD.version + 1;
    NEW.updated_at := now();
    RETURN NEW;
END $$;


--
-- Name: fn_auditar_cambio(); Type: FUNCTION; Schema: mpaz_matricula; Owner: -
--

CREATE FUNCTION mpaz_matricula.fn_auditar_cambio() RETURNS trigger
    LANGUAGE plpgsql
    SET search_path TO 'mpaz_matricula', 'public'
    AS $$
DECLARE
    v_func INTEGER := NULLIF(current_setting('app.funcionario_id', TRUE), '')::INTEGER;
BEGIN
    IF TG_OP = 'DELETE' THEN
        INSERT INTO historial_cambios (tabla, registro_id, accion, datos_anteriores, funcionario_id)
        VALUES (TG_TABLE_NAME, (to_jsonb(OLD) ->> 'id')::BIGINT, 'DELETE', to_jsonb(OLD), v_func);
    ELSIF TG_OP = 'UPDATE' THEN
        INSERT INTO historial_cambios (tabla, registro_id, accion, datos_anteriores, datos_nuevos, funcionario_id)
        VALUES (TG_TABLE_NAME, (to_jsonb(NEW) ->> 'id')::BIGINT, 'UPDATE', to_jsonb(OLD), to_jsonb(NEW), v_func);
    ELSE
        INSERT INTO historial_cambios (tabla, registro_id, accion, datos_nuevos, funcionario_id)
        VALUES (TG_TABLE_NAME, (to_jsonb(NEW) ->> 'id')::BIGINT, 'INSERT', to_jsonb(NEW), v_func);
    END IF;
    RETURN NULL;
END $$;


--
-- Name: fn_auditar_funcionario_rol(); Type: FUNCTION; Schema: mpaz_matricula; Owner: -
--

CREATE FUNCTION mpaz_matricula.fn_auditar_funcionario_rol() RETURNS trigger
    LANGUAGE plpgsql
    SET search_path TO 'mpaz_matricula', 'public'
    AS $$
DECLARE
    v_func INTEGER := NULLIF(current_setting('app.funcionario_id', TRUE), '')::INTEGER;
    r funcionario_rol%ROWTYPE;
BEGIN
    r := CASE WHEN TG_OP = 'DELETE' THEN OLD ELSE NEW END;
    INSERT INTO historial_cambios (tabla, registro_id, accion, datos_anteriores, datos_nuevos, funcionario_id)
    VALUES ('funcionario_rol', r.funcionario_id, TG_OP,
            CASE WHEN TG_OP <> 'INSERT' THEN to_jsonb(OLD) END,
            CASE WHEN TG_OP <> 'DELETE' THEN to_jsonb(NEW) END, v_func);
    RETURN NULL;
END $$;


--
-- Name: fn_bloquear_delete(); Type: FUNCTION; Schema: mpaz_matricula; Owner: -
--

CREATE FUNCTION mpaz_matricula.fn_bloquear_delete() RETURNS trigger
    LANGUAGE plpgsql
    SET search_path TO 'mpaz_matricula', 'public'
    AS $$
BEGIN
    RAISE EXCEPTION 'No se permite borrar filas de %: usar estado o vigencia', TG_TABLE_NAME
        USING ERRCODE = 'integrity_constraint_violation';
END $$;


--
-- Name: fn_ficha_asignar_folio(); Type: FUNCTION; Schema: mpaz_matricula; Owner: -
--

CREATE FUNCTION mpaz_matricula.fn_ficha_asignar_folio() RETURNS trigger
    LANGUAGE plpgsql
    SET search_path TO 'mpaz_matricula', 'public'
    AS $$
BEGIN
    IF NEW.folio IS NULL OR NEW.folio = '' THEN
        NEW.folio := siguiente_folio((SELECT anio FROM matricula_anual WHERE id = NEW.matricula_id));
    END IF;
    RETURN NEW;
END $$;


--
-- Name: fn_ficha_proteger(); Type: FUNCTION; Schema: mpaz_matricula; Owner: -
--

CREATE FUNCTION mpaz_matricula.fn_ficha_proteger() RETURNS trigger
    LANGUAGE plpgsql
    SET search_path TO 'mpaz_matricula', 'public'
    AS $$
BEGIN
    IF NEW.matricula_id   <> OLD.matricula_id
       OR NEW.numero_version <> OLD.numero_version
       OR NEW.folio       <> OLD.folio
       OR NEW.datos_snapshot IS DISTINCT FROM OLD.datos_snapshot
       OR NEW.pdf_documento_id IS DISTINCT FROM OLD.pdf_documento_id
       OR NEW.generada_en <> OLD.generada_en THEN
        RAISE EXCEPTION 'La ficha % está cerrada: crear una versión nueva en vez de editarla', OLD.folio
            USING ERRCODE = 'integrity_constraint_violation';
    END IF;
    IF OLD.estado_validacion = 'VALIDADA' AND (
           NEW.escaneo_documento_id IS DISTINCT FROM OLD.escaneo_documento_id
        OR NEW.firmante_persona_id  IS DISTINCT FROM OLD.firmante_persona_id
        OR NEW.fecha_firma          IS DISTINCT FROM OLD.fecha_firma) THEN
        RAISE EXCEPTION 'La ficha % ya fue validada: no se puede cambiar su firma ni su escaneo', OLD.folio
            USING ERRCODE = 'integrity_constraint_violation';
    END IF;
    RETURN NEW;
END $$;


--
-- Name: fn_solo_insercion(); Type: FUNCTION; Schema: mpaz_matricula; Owner: -
--

CREATE FUNCTION mpaz_matricula.fn_solo_insercion() RETURNS trigger
    LANGUAGE plpgsql
    SET search_path TO 'mpaz_matricula', 'public'
    AS $$
BEGIN
    RAISE EXCEPTION 'La tabla % es solo-inserción: % no permitido', TG_TABLE_NAME, TG_OP
        USING ERRCODE = 'integrity_constraint_violation';
END $$;


--
-- Name: fn_validar_administracion(); Type: FUNCTION; Schema: mpaz_matricula; Owner: -
--

CREATE FUNCTION mpaz_matricula.fn_validar_administracion() RETURNS trigger
    LANGUAGE plpgsql
    SET search_path TO 'mpaz_matricula', 'public'
    AS $$
DECLARE
    p   prescripcion%ROWTYPE;
    a   autorizacion%ROWTYPE;
    dia DATE := (NEW.administrado_en AT TIME ZONE 'America/Santiago')::DATE;
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM funcionario_rol fr
        JOIN rol r ON r.id = fr.rol_id
        JOIN funcionario f ON f.id = fr.funcionario_id
        WHERE fr.funcionario_id = NEW.tens_id AND r.codigo = 'TENS'
          AND f.activo AND (fr.hasta IS NULL OR fr.hasta >= dia)) THEN
        RAISE EXCEPTION 'Solo un funcionario con rol TENS activo puede registrar administración de medicamentos'
            USING ERRCODE = 'insufficient_privilege';
    END IF;

    SELECT * INTO p FROM prescripcion  WHERE id = NEW.prescripcion_id;
    SELECT * INTO a FROM autorizacion  WHERE id = p.autorizacion_id;

    IF p.estado <> 'VIGENTE' OR p.validada_en IS NULL THEN
        RAISE EXCEPTION 'La orden médica no está vigente y validada (estado: %)', p.estado
            USING ERRCODE = 'check_violation';
    END IF;
    IF dia < p.vigente_desde OR dia > p.vigente_hasta THEN
        RAISE EXCEPTION 'La fecha % está fuera de la vigencia de la orden (% a %)',
            dia, p.vigente_desde, p.vigente_hasta USING ERRCODE = 'check_violation';
    END IF;
    IF a.estado <> 'OTORGADA' OR a.revocada_en IS NOT NULL THEN
        RAISE EXCEPTION 'La autorización del apoderado no está otorgada (estado: %)', a.estado
            USING ERRCODE = 'check_violation';
    END IF;
    IF (a.vigente_desde IS NOT NULL AND dia < a.vigente_desde)
       OR (a.vigente_hasta IS NOT NULL AND dia > a.vigente_hasta) THEN
        RAISE EXCEPTION 'La autorización del apoderado está fuera de su vigencia'
            USING ERRCODE = 'check_violation';
    END IF;
    RETURN NEW;
END $$;


--
-- Name: fn_validar_atencion_tens(); Type: FUNCTION; Schema: mpaz_matricula; Owner: -
--

CREATE FUNCTION mpaz_matricula.fn_validar_atencion_tens() RETURNS trigger
    LANGUAGE plpgsql
    AS $$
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


--
-- Name: normalizar_rut(text); Type: FUNCTION; Schema: mpaz_matricula; Owner: -
--

CREATE FUNCTION mpaz_matricula.normalizar_rut(p text) RETURNS text
    LANGUAGE plpgsql IMMUTABLE
    SET search_path TO 'mpaz_matricula', 'public'
    AS $$
DECLARE v TEXT := upper(regexp_replace(coalesce(p, ''), '[\.\s]', '', 'g'));
BEGIN
    IF position('-' IN v) = 0 AND length(v) >= 2 THEN
        v := substr(v, 1, length(v) - 1) || '-' || right(v, 1);
    END IF;
    RETURN v;
END $$;


--
-- Name: rut_valido(text); Type: FUNCTION; Schema: mpaz_matricula; Owner: -
--

CREATE FUNCTION mpaz_matricula.rut_valido(p text) RETURNS boolean
    LANGUAGE plpgsql IMMUTABLE
    SET search_path TO 'mpaz_matricula', 'public'
    AS $_$
DECLARE
    cuerpo   TEXT;
    dv       TEXT;
    suma     INTEGER := 0;
    factor   INTEGER := 2;
    resto    INTEGER;
    esperado TEXT;
BEGIN
    IF p IS NULL OR p !~ '^[0-9]{7,8}-[0-9K]$' THEN
        RETURN FALSE;
    END IF;
    cuerpo := split_part(p, '-', 1);
    dv     := split_part(p, '-', 2);
    FOR i IN REVERSE length(cuerpo)..1 LOOP
        suma   := suma + substr(cuerpo, i, 1)::INTEGER * factor;
        factor := CASE WHEN factor = 7 THEN 2 ELSE factor + 1 END;
    END LOOP;
    resto    := 11 - (suma % 11);
    esperado := CASE resto WHEN 11 THEN '0' WHEN 10 THEN 'K' ELSE resto::TEXT END;
    RETURN dv = esperado;
END $_$;


--
-- Name: siguiente_folio(smallint); Type: FUNCTION; Schema: mpaz_matricula; Owner: -
--

CREATE FUNCTION mpaz_matricula.siguiente_folio(p_anio smallint) RETURNS text
    LANGUAGE plpgsql
    SET search_path TO 'mpaz_matricula', 'public'
    AS $$
DECLARE n INTEGER;
BEGIN
    INSERT INTO folio_secuencia (anio, ultimo) VALUES (p_anio, 1)
    ON CONFLICT (anio) DO UPDATE SET ultimo = folio_secuencia.ultimo + 1
    RETURNING ultimo INTO n;
    RETURN 'MP-' || p_anio || '-' || lpad(n::TEXT, 5, '0');
END $$;


SET default_table_access_method = heap;

--
-- Name: AspNetRoleClaims; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula."AspNetRoleClaims" (
    "Id" integer NOT NULL,
    "RoleId" text NOT NULL,
    "ClaimType" text,
    "ClaimValue" text
);


--
-- Name: AspNetRoleClaims_Id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula."AspNetRoleClaims" ALTER COLUMN "Id" ADD GENERATED BY DEFAULT AS IDENTITY (
    SEQUENCE NAME mpaz_matricula."AspNetRoleClaims_Id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: AspNetRoles; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula."AspNetRoles" (
    "Id" text NOT NULL,
    "Name" character varying(256),
    "NormalizedName" character varying(256),
    "ConcurrencyStamp" text
);


--
-- Name: AspNetUserClaims; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula."AspNetUserClaims" (
    "Id" integer NOT NULL,
    "UserId" text NOT NULL,
    "ClaimType" text,
    "ClaimValue" text
);


--
-- Name: AspNetUserClaims_Id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula."AspNetUserClaims" ALTER COLUMN "Id" ADD GENERATED BY DEFAULT AS IDENTITY (
    SEQUENCE NAME mpaz_matricula."AspNetUserClaims_Id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: AspNetUserLogins; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula."AspNetUserLogins" (
    "LoginProvider" text NOT NULL,
    "ProviderKey" text NOT NULL,
    "ProviderDisplayName" text,
    "UserId" text NOT NULL
);


--
-- Name: AspNetUserRoles; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula."AspNetUserRoles" (
    "UserId" text NOT NULL,
    "RoleId" text NOT NULL
);


--
-- Name: AspNetUserTokens; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula."AspNetUserTokens" (
    "UserId" text NOT NULL,
    "LoginProvider" text NOT NULL,
    "Name" text NOT NULL,
    "Value" text
);


--
-- Name: AspNetUsers; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula."AspNetUsers" (
    "Id" text NOT NULL,
    "UserName" character varying(256),
    "NormalizedUserName" character varying(256),
    "Email" character varying(256),
    "NormalizedEmail" character varying(256),
    "EmailConfirmed" boolean NOT NULL,
    "PasswordHash" text,
    "SecurityStamp" text,
    "ConcurrencyStamp" text,
    "PhoneNumber" text,
    "PhoneNumberConfirmed" boolean NOT NULL,
    "TwoFactorEnabled" boolean NOT NULL,
    "LockoutEnd" timestamp with time zone,
    "LockoutEnabled" boolean NOT NULL,
    "AccessFailedCount" integer NOT NULL
);


--
-- Name: __EFMigrationsHistory; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula."__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL
);


--
-- Name: administracion_medicamento; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.administracion_medicamento (
    id integer NOT NULL,
    prescripcion_id integer NOT NULL,
    administrado_en timestamp with time zone NOT NULL,
    dosis_cantidad numeric(8,2) NOT NULL,
    dosis_unidad character varying(20) NOT NULL,
    tens_id integer NOT NULL,
    incidencias text,
    observaciones text,
    corrige_a_id integer,
    registrado_en timestamp with time zone DEFAULT now() NOT NULL,
    CONSTRAINT administracion_medicamento_dosis_cantidad_check CHECK ((dosis_cantidad > (0)::numeric))
);


--
-- Name: administracion_medicamento_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.administracion_medicamento ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.administracion_medicamento_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: alerta_revision; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.alerta_revision (
    id bigint NOT NULL,
    revisada_en timestamp with time zone DEFAULT now() NOT NULL,
    anio smallint NOT NULL,
    vencidas_autorizaciones integer DEFAULT 0 NOT NULL,
    vencidas_prescripciones integer DEFAULT 0 NOT NULL,
    por_vencer_autorizaciones integer DEFAULT 0 NOT NULL,
    por_vencer_prescripciones integer DEFAULT 0 NOT NULL,
    resumen text NOT NULL,
    CONSTRAINT alerta_revision_anio_check CHECK (((anio >= 2000) AND (anio <= 2100))),
    CONSTRAINT alerta_revision_por_vencer_autorizaciones_check CHECK ((por_vencer_autorizaciones >= 0)),
    CONSTRAINT alerta_revision_por_vencer_prescripciones_check CHECK ((por_vencer_prescripciones >= 0)),
    CONSTRAINT alerta_revision_vencidas_autorizaciones_check CHECK ((vencidas_autorizaciones >= 0)),
    CONSTRAINT alerta_revision_vencidas_prescripciones_check CHECK ((vencidas_prescripciones >= 0))
);


--
-- Name: TABLE alerta_revision; Type: COMMENT; Schema: mpaz_matricula; Owner: -
--

COMMENT ON TABLE mpaz_matricula.alerta_revision IS 'Resumen periódico de v_alertas_vencimiento escrito por el proceso programado MAT-17. Se conserva 12 meses (decisiones 13 y 14); la constancia académica y el expediente no se podan.';


--
-- Name: COLUMN alerta_revision.anio; Type: COMMENT; Schema: mpaz_matricula; Owner: -
--

COMMENT ON COLUMN mpaz_matricula.alerta_revision.anio IS 'Año escolar activo al momento de la revisión.';


--
-- Name: COLUMN alerta_revision.resumen; Type: COMMENT; Schema: mpaz_matricula; Owner: -
--

COMMENT ON COLUMN mpaz_matricula.alerta_revision.resumen IS 'Texto listo para mostrar junto a la última revisión automática.';


--
-- Name: alerta_revision_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.alerta_revision ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.alerta_revision_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: anio_escolar; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.anio_escolar (
    anio smallint NOT NULL,
    activo_matricula boolean DEFAULT false NOT NULL,
    apertura date,
    cierre date,
    actualizado_en timestamp with time zone DEFAULT now() NOT NULL,
    CONSTRAINT anio_escolar_anio_check CHECK (((anio >= 2000) AND (anio <= 2100))),
    CONSTRAINT ck_anio_ventana CHECK (((cierre IS NULL) OR (apertura IS NULL) OR (cierre >= apertura)))
);


--
-- Name: TABLE anio_escolar; Type: COMMENT; Schema: mpaz_matricula; Owner: -
--

COMMENT ON TABLE mpaz_matricula.anio_escolar IS 'Años escolares del portal. Sólo uno tiene activo_matricula = true: el que usa Matrícula.';


--
-- Name: COLUMN anio_escolar.activo_matricula; Type: COMMENT; Schema: mpaz_matricula; Owner: -
--

COMMENT ON COLUMN mpaz_matricula.anio_escolar.activo_matricula IS 'Año con el que se generan matrículas, fichas y folios nuevos. Se cambia desde Configuración.';


--
-- Name: COLUMN anio_escolar.apertura; Type: COMMENT; Schema: mpaz_matricula; Owner: -
--

COMMENT ON COLUMN mpaz_matricula.anio_escolar.apertura IS 'Inicio del periodo de matrícula (opcional; permite automatizar la apertura por fecha).';


--
-- Name: COLUMN anio_escolar.cierre; Type: COMMENT; Schema: mpaz_matricula; Owner: -
--

COMMENT ON COLUMN mpaz_matricula.anio_escolar.cierre IS 'Fin del periodo de matrícula (opcional).';


--
-- Name: antecedente_apoyo; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.antecedente_apoyo (
    id integer NOT NULL,
    estudiante_id integer NOT NULL,
    participa_pie character varying(10) DEFAULT 'PENDIENTE'::character varying NOT NULL,
    apoyos_informados text,
    tiene_diagnostico boolean,
    documento_id integer,
    created_at timestamp with time zone DEFAULT now() NOT NULL,
    updated_at timestamp with time zone DEFAULT now() NOT NULL,
    version integer DEFAULT 1 NOT NULL,
    CONSTRAINT antecedente_apoyo_participa_pie_check CHECK (((participa_pie)::text = ANY (ARRAY[('SI'::character varying)::text, ('NO'::character varying)::text, ('PENDIENTE'::character varying)::text])))
);


--
-- Name: antecedente_apoyo_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.antecedente_apoyo ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.antecedente_apoyo_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: antecedente_salud; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.antecedente_salud (
    id integer NOT NULL,
    estudiante_id integer NOT NULL,
    tiene_situacion_medica boolean,
    necesidades_atencion text,
    contacto_sanitario_nombre character varying(150),
    contacto_sanitario_telefono character varying(20),
    created_at timestamp with time zone DEFAULT now() NOT NULL,
    updated_at timestamp with time zone DEFAULT now() NOT NULL,
    version integer DEFAULT 1 NOT NULL,
    sale_al_bano boolean
);


--
-- Name: COLUMN antecedente_salud.sale_al_bano; Type: COMMENT; Schema: mpaz_matricula; Owner: -
--

COMMENT ON COLUMN mpaz_matricula.antecedente_salud.sale_al_bano IS '¿Requiere salir al baño durante la jornada? (ficha, MAT-05)';


--
-- Name: antecedente_salud_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.antecedente_salud ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.antecedente_salud_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: atencion_tens; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.atencion_tens (
    id integer NOT NULL,
    estudiante_id integer NOT NULL,
    atendido_en timestamp with time zone NOT NULL,
    motivo text NOT NULL,
    tratamiento text NOT NULL,
    tens_id integer NOT NULL,
    registrado_en timestamp with time zone DEFAULT now() NOT NULL,
    CONSTRAINT atencion_tens_motivo_check CHECK ((char_length(btrim(motivo)) > 0)),
    CONSTRAINT atencion_tens_tratamiento_check CHECK ((char_length(btrim(tratamiento)) > 0))
);


--
-- Name: atencion_tens_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.atencion_tens ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.atencion_tens_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: autorizacion; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.autorizacion (
    id integer NOT NULL,
    estudiante_id integer NOT NULL,
    tipo character varying(15) NOT NULL,
    plantilla_id integer NOT NULL,
    estado character varying(12) DEFAULT 'PENDIENTE'::character varying NOT NULL,
    proposito text,
    firmante_persona_id integer,
    fecha_firma date,
    ficha_version_id integer,
    documento_id integer,
    vigente_desde date,
    vigente_hasta date,
    revocada_en timestamp with time zone,
    revocada_registrada_por integer,
    motivo_revocacion text,
    created_at timestamp with time zone DEFAULT now() NOT NULL,
    updated_at timestamp with time zone DEFAULT now() NOT NULL,
    version integer DEFAULT 1 NOT NULL,
    CONSTRAINT autorizacion_estado_check CHECK (((estado)::text = ANY (ARRAY[('PENDIENTE'::character varying)::text, ('OTORGADA'::character varying)::text, ('RECHAZADA'::character varying)::text, ('REVOCADA'::character varying)::text, ('VENCIDA'::character varying)::text, ('REEMPLAZADA'::character varying)::text]))),
    CONSTRAINT autorizacion_tipo_check CHECK (((tipo)::text = ANY ((ARRAY['IMAGEN'::character varying, 'CONVIVENCIA'::character varying, 'MEDICACION'::character varying, 'PIE'::character varying])::text[]))),
    CONSTRAINT ck_aut_otorgada CHECK ((((estado)::text <> 'OTORGADA'::text) OR ((firmante_persona_id IS NOT NULL) AND (fecha_firma IS NOT NULL)))),
    CONSTRAINT ck_aut_revocada CHECK ((((estado)::text <> 'REVOCADA'::text) OR (revocada_en IS NOT NULL))),
    CONSTRAINT ck_aut_vigencia CHECK (((vigente_hasta IS NULL) OR (vigente_desde IS NULL) OR (vigente_hasta >= vigente_desde)))
);


--
-- Name: autorizacion_alcance; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.autorizacion_alcance (
    id integer NOT NULL,
    autorizacion_id integer NOT NULL,
    alcance character varying(60) NOT NULL,
    otorgado boolean NOT NULL
);


--
-- Name: autorizacion_alcance_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.autorizacion_alcance ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.autorizacion_alcance_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: autorizacion_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.autorizacion ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.autorizacion_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: certificado_emitido; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.certificado_emitido (
    id integer NOT NULL,
    folio text NOT NULL,
    codigo_hash text NOT NULL,
    matricula_id integer NOT NULL,
    estudiante_id integer NOT NULL,
    anio smallint NOT NULL,
    emitido_por integer,
    emitido_en timestamp with time zone DEFAULT now() NOT NULL,
    proposito text,
    anulado_en timestamp with time zone,
    anulado_por integer,
    firmante_nombre character varying(150),
    firmante_cargo character varying(120)
);


--
-- Name: COLUMN certificado_emitido.firmante_nombre; Type: COMMENT; Schema: mpaz_matricula; Owner: -
--

COMMENT ON COLUMN mpaz_matricula.certificado_emitido.firmante_nombre IS 'Nombre del subrogante que firma (funcionario que emite)';


--
-- Name: COLUMN certificado_emitido.firmante_cargo; Type: COMMENT; Schema: mpaz_matricula; Owner: -
--

COMMENT ON COLUMN mpaz_matricula.certificado_emitido.firmante_cargo IS 'Cargo impreso en el certificado: Director';


--
-- Name: certificado_emitido_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.certificado_emitido ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.certificado_emitido_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: comuna; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.comuna (
    id integer NOT NULL,
    nombre character varying(100) NOT NULL
);


--
-- Name: comuna_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.comuna ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.comuna_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: constancia_egreso; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.constancia_egreso (
    id integer NOT NULL,
    folio text NOT NULL,
    egreso_id integer NOT NULL,
    estudiante_id integer NOT NULL,
    anio smallint NOT NULL,
    emitido_por integer,
    emitido_en timestamp with time zone DEFAULT now() NOT NULL,
    firmante_nombre character varying(150),
    firmante_cargo character varying(120),
    provisional boolean DEFAULT true NOT NULL,
    anulado_en timestamp with time zone,
    anulado_por integer
);


--
-- Name: constancia_egreso_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.constancia_egreso ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.constancia_egreso_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: contacto_emergencia; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.contacto_emergencia (
    id integer NOT NULL,
    estudiante_id integer NOT NULL,
    orden smallint DEFAULT 1 NOT NULL,
    nombre character varying(150) NOT NULL,
    telefono character varying(20) NOT NULL,
    vinculo character varying(50) NOT NULL,
    vigente_desde date DEFAULT CURRENT_DATE NOT NULL,
    vigente_hasta date,
    CONSTRAINT ck_ce_vigencia CHECK (((vigente_hasta IS NULL) OR (vigente_hasta >= vigente_desde))),
    CONSTRAINT contacto_emergencia_orden_check CHECK ((orden >= 1))
);


--
-- Name: contacto_emergencia_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.contacto_emergencia ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.contacto_emergencia_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: curso; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.curso (
    id integer NOT NULL,
    nombre character varying(20) NOT NULL,
    activo boolean DEFAULT true NOT NULL
);


--
-- Name: curso_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.curso ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.curso_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: documento; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.documento (
    id integer NOT NULL,
    estudiante_id integer NOT NULL,
    matricula_id integer,
    tipo character varying(30) NOT NULL,
    sensibilidad character varying(10) DEFAULT 'GENERAL'::character varying NOT NULL,
    nombre_original character varying(255) NOT NULL,
    mime_type character varying(100) NOT NULL,
    tamano_bytes integer NOT NULL,
    ruta_almacenamiento text NOT NULL,
    hash_sha256 character(64) NOT NULL,
    estado_analisis character varying(10) DEFAULT 'PENDIENTE'::character varying NOT NULL,
    activo boolean DEFAULT true NOT NULL,
    reemplaza_id integer,
    subido_por integer NOT NULL,
    subido_en timestamp with time zone DEFAULT now() NOT NULL,
    CONSTRAINT ck_documento_sensibilidad CHECK (
CASE tipo
    WHEN 'ORDEN_MEDICA'::text THEN ((sensibilidad)::text = 'SALUD'::text)
    WHEN 'RESPALDO_SALUD'::text THEN ((sensibilidad)::text = 'SALUD'::text)
    WHEN 'CERTIFICADO_PIE'::text THEN ((sensibilidad)::text = 'PIE'::text)
    WHEN 'DOCUMENTO_JUDICIAL'::text THEN ((sensibilidad)::text = 'JUDICIAL'::text)
    ELSE true
END),
    CONSTRAINT ck_documento_tamano CHECK (((tamano_bytes >= 1) AND (tamano_bytes <= 15728640))),
    CONSTRAINT documento_estado_analisis_check CHECK (((estado_analisis)::text = ANY (ARRAY[('PENDIENTE'::character varying)::text, ('LIMPIO'::character varying)::text, ('RECHAZADO'::character varying)::text]))),
    CONSTRAINT documento_hash_sha256_check CHECK ((hash_sha256 ~ '^[0-9a-f]{64}$'::text)),
    CONSTRAINT documento_mime_type_check CHECK (((mime_type)::text = ANY (ARRAY[('application/pdf'::character varying)::text, ('image/jpeg'::character varying)::text, ('image/png'::character varying)::text]))),
    CONSTRAINT documento_sensibilidad_check CHECK (((sensibilidad)::text = ANY (ARRAY[('GENERAL'::character varying)::text, ('SALUD'::character varying)::text, ('PIE'::character varying)::text, ('JUDICIAL'::character varying)::text]))),
    CONSTRAINT documento_tipo_check CHECK (((tipo)::text = ANY (ARRAY[('FICHA_PDF'::character varying)::text, ('FICHA_FIRMADA'::character varying)::text, ('ANEXO_FIRMADO'::character varying)::text, ('CEDULA_IDENTIDAD'::character varying)::text, ('CERTIFICADO_NACIMIENTO'::character varying)::text, ('PODER_TERCERO'::character varying)::text, ('ORDEN_MEDICA'::character varying)::text, ('RESPALDO_SALUD'::character varying)::text, ('CERTIFICADO_PIE'::character varying)::text, ('DOCUMENTO_JUDICIAL'::character varying)::text, ('OTRO'::character varying)::text])))
);


--
-- Name: documento_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.documento ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.documento_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: egreso_estudiante; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.egreso_estudiante (
    id integer NOT NULL,
    estudiante_id integer NOT NULL,
    anio smallint NOT NULL,
    registrado_en timestamp with time zone DEFAULT now() NOT NULL,
    registrado_por integer NOT NULL,
    observacion text,
    anulado_en timestamp with time zone,
    anulado_por integer,
    motivo_anulacion text,
    corregido_en timestamp with time zone,
    corregido_por integer,
    motivo_correccion text,
    CONSTRAINT ck_egreso_anulacion CHECK (((anulado_en IS NULL) OR ((anulado_por IS NOT NULL) AND (char_length(btrim(COALESCE(motivo_anulacion, ''::text))) > 0)))),
    CONSTRAINT egreso_estudiante_anio_check CHECK (((anio >= 2000) AND (anio <= 2200)))
);


--
-- Name: egreso_estudiante_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.egreso_estudiante ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.egreso_estudiante_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: estudiante; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.estudiante (
    id integer NOT NULL,
    tipo_identificador character varying(10) DEFAULT 'RUN'::character varying NOT NULL,
    identificador character varying(20) NOT NULL,
    nombres character varying(100) NOT NULL,
    apellido_paterno character varying(50) NOT NULL,
    apellido_materno character varying(50),
    fecha_nacimiento date NOT NULL,
    nacionalidad character varying(50) NOT NULL,
    domicilio character varying(200) NOT NULL,
    comuna_id integer,
    sale_solo_final_jornada boolean,
    created_at timestamp with time zone DEFAULT now() NOT NULL,
    updated_at timestamp with time zone DEFAULT now() NOT NULL,
    version integer DEFAULT 1 NOT NULL,
    CONSTRAINT ck_estudiante_run CHECK ((((tipo_identificador)::text <> 'RUN'::text) OR mpaz_matricula.rut_valido((identificador)::text))),
    CONSTRAINT estudiante_tipo_identificador_check CHECK (((tipo_identificador)::text = ANY (ARRAY[('RUN'::character varying)::text, ('IPE'::character varying)::text, ('IPA'::character varying)::text, ('OTRO'::character varying)::text])))
);


--
-- Name: estudiante_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.estudiante ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.estudiante_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: estudiante_persona; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.estudiante_persona (
    id integer NOT NULL,
    estudiante_id integer NOT NULL,
    persona_id integer NOT NULL,
    parentesco character varying(10) NOT NULL,
    vinculo character varying(50),
    tipo_apoderado character varying(15),
    tiene_restriccion boolean,
    vigente_desde date DEFAULT CURRENT_DATE NOT NULL,
    vigente_hasta date,
    created_at timestamp with time zone DEFAULT now() NOT NULL,
    updated_at timestamp with time zone DEFAULT now() NOT NULL,
    version integer DEFAULT 1 NOT NULL,
    CONSTRAINT ck_ep_vigencia CHECK (((vigente_hasta IS NULL) OR (vigente_hasta >= vigente_desde))),
    CONSTRAINT ck_ep_vinculo CHECK ((((parentesco)::text <> 'OTRO'::text) OR (vinculo IS NOT NULL))),
    CONSTRAINT estudiante_persona_parentesco_check CHECK (((parentesco)::text = ANY (ARRAY[('MADRE'::character varying)::text, ('PADRE'::character varying)::text, ('OTRO'::character varying)::text]))),
    CONSTRAINT estudiante_persona_tipo_apoderado_check CHECK (((tipo_apoderado)::text = ANY (ARRAY[('PRINCIPAL'::character varying)::text, ('SECUNDARIO'::character varying)::text])))
);


--
-- Name: estudiante_persona_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.estudiante_persona ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.estudiante_persona_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: ficha_medica_funcionario; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.ficha_medica_funcionario (
    id integer NOT NULL,
    funcionario_id integer NOT NULL,
    tipo text NOT NULL,
    descripcion text,
    emisor text,
    emitido_en date,
    vigente_hasta date,
    archivo_ruta text,
    archivo_nombre text,
    registrado_por integer,
    registrado_en timestamp with time zone DEFAULT now() NOT NULL
);


--
-- Name: ficha_medica_funcionario_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.ficha_medica_funcionario ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.ficha_medica_funcionario_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: ficha_salud_funcionario; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.ficha_salud_funcionario (
    id integer NOT NULL,
    funcionario_id integer NOT NULL,
    nombre_completo text NOT NULL,
    rut text,
    pasaporte text,
    telefono_personal text,
    direccion_personal text,
    contacto1_nombre text,
    contacto1_telefono text,
    contacto2_nombre text,
    contacto2_telefono text,
    sistema_salud text,
    centro_medico_preferente text,
    centro_ubicacion text,
    centro_telefono text,
    ambulancia_convenio text,
    ambulancia_telefono text,
    seguro_complementario text,
    otros text,
    alergias_medicamentos text,
    enfermedades_cronicas text,
    medicamentos_frecuentes text,
    acepta_transfusion text,
    motivo_transfusion text,
    registrado_por integer,
    registrado_en timestamp with time zone DEFAULT now() NOT NULL,
    CONSTRAINT ficha_salud_documento_chk CHECK (((rut IS NOT NULL) OR (pasaporte IS NOT NULL))),
    CONSTRAINT ficha_salud_funcionario_acepta_transfusion_check CHECK (((acepta_transfusion IS NULL) OR (acepta_transfusion = ANY (ARRAY['Si'::text, 'No'::text])))),
    CONSTRAINT ficha_salud_funcionario_sistema_salud_check CHECK (((sistema_salud IS NULL) OR (sistema_salud = ANY (ARRAY['Fonasa'::text, 'Isapre'::text, 'Otro'::text])))),
    CONSTRAINT ficha_salud_motivo_chk CHECK (((acepta_transfusion IS DISTINCT FROM 'No'::text) OR (motivo_transfusion IS NOT NULL)))
);


--
-- Name: ficha_salud_funcionario_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.ficha_salud_funcionario ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.ficha_salud_funcionario_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: ficha_version; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.ficha_version (
    id integer NOT NULL,
    matricula_id integer NOT NULL,
    numero_version smallint DEFAULT 1 NOT NULL,
    folio character varying(20) NOT NULL,
    estado character varying(12) DEFAULT 'VIGENTE'::character varying NOT NULL,
    datos_snapshot jsonb NOT NULL,
    motivo_correccion text,
    generada_por integer NOT NULL,
    generada_en timestamp with time zone DEFAULT now() NOT NULL,
    pdf_documento_id integer,
    firmante_persona_id integer,
    fecha_firma date,
    escaneo_documento_id integer,
    escaneo_subido_por integer,
    escaneo_subido_en timestamp with time zone,
    ubicacion_original_fisico character varying(200),
    estado_validacion character varying(10) DEFAULT 'PENDIENTE'::character varying NOT NULL,
    validado_por integer,
    validado_en timestamp with time zone,
    observacion_validacion text,
    CONSTRAINT ck_ficha_correccion CHECK (((numero_version = 1) OR (motivo_correccion IS NOT NULL))),
    CONSTRAINT ck_ficha_validada CHECK ((((estado_validacion)::text <> 'VALIDADA'::text) OR ((escaneo_documento_id IS NOT NULL) AND (fecha_firma IS NOT NULL) AND (validado_por IS NOT NULL) AND (validado_en IS NOT NULL)))),
    CONSTRAINT ficha_version_estado_check CHECK (((estado)::text = ANY (ARRAY[('VIGENTE'::character varying)::text, ('REEMPLAZADA'::character varying)::text]))),
    CONSTRAINT ficha_version_estado_validacion_check CHECK (((estado_validacion)::text = ANY (ARRAY[('PENDIENTE'::character varying)::text, ('VALIDADA'::character varying)::text, ('OBSERVADA'::character varying)::text]))),
    CONSTRAINT ficha_version_numero_version_check CHECK ((numero_version >= 1))
);


--
-- Name: ficha_version_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.ficha_version ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.ficha_version_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: folio_secuencia; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.folio_secuencia (
    anio smallint NOT NULL,
    ultimo integer DEFAULT 0 NOT NULL
);


--
-- Name: funcionario; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.funcionario (
    id integer NOT NULL,
    nombre character varying(150) NOT NULL,
    correo character varying(255) NOT NULL,
    sso_sujeto character varying(255),
    activo boolean DEFAULT true NOT NULL,
    created_at timestamp with time zone DEFAULT now() NOT NULL
);


--
-- Name: funcionario_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.funcionario ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.funcionario_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: funcionario_rol; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.funcionario_rol (
    funcionario_id integer NOT NULL,
    rol_id integer NOT NULL,
    desde date DEFAULT CURRENT_DATE NOT NULL,
    hasta date,
    CONSTRAINT ck_funcionario_rol_fechas CHECK (((hasta IS NULL) OR (hasta >= desde)))
);


--
-- Name: historial_cambios; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.historial_cambios (
    id bigint NOT NULL,
    tabla character varying(63) NOT NULL,
    registro_id bigint NOT NULL,
    accion character varying(6) NOT NULL,
    datos_anteriores jsonb,
    datos_nuevos jsonb,
    funcionario_id integer,
    cambiado_en timestamp with time zone DEFAULT now() NOT NULL,
    CONSTRAINT historial_cambios_accion_check CHECK (((accion)::text = ANY (ARRAY[('INSERT'::character varying)::text, ('UPDATE'::character varying)::text, ('DELETE'::character varying)::text])))
);


--
-- Name: historial_cambios_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.historial_cambios ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.historial_cambios_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: import_carga_2026; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.import_carga_2026 (
    id integer NOT NULL,
    "EST_ORD" integer,
    "EST_CURSO" character varying(300),
    "EST_NOMBRES" character varying(300),
    "EST_APELLIDOS" character varying(300),
    "EST_RUT" character varying(300),
    "EST_NACIMIENTO" date,
    "EST_PAIS" character varying(300),
    "EST_DIRECCION" character varying(300),
    "EST_COMUNA" character varying(300),
    "MAD_NOM" character varying(300),
    "MAD_RUT" character varying(300),
    "MAD_CEL" character varying(300),
    "MAD_EST" character varying(300),
    "MAD_DIR" character varying(300),
    "MAD_COR" character varying(300),
    "MAD_REST" character varying(300),
    "PAD_NOM" character varying(300),
    "PAD_RUT" character varying(300),
    "PAD_CEL" character varying(300),
    "PAD_EST" character varying(300),
    "PAD_DIR" character varying(300),
    "PAD_COR" character varying(300),
    "PAD_REST" character varying(300),
    "AP1_NOM" character varying(300),
    "AP1_RUT" character varying(300),
    "AP1_CEL" character varying(300),
    "AP1_VIN" character varying(300),
    "AP1_COR" character varying(300),
    "AP2_NOM" character varying(300),
    "AP2_RUT" character varying(300),
    "AP2_CEL" character varying(300),
    "AP2_VIN" character varying(300),
    "AP2_COR" character varying(300),
    "EME1_NOM" character varying(300),
    "EME1_CEL" character varying(300),
    "EME1_VIN" character varying(300),
    "EME2_NOM" character varying(300),
    "EME2_CEL" character varying(300),
    "EME2_VIN" character varying(300),
    "RET_SOLO" character varying(300),
    "RET1_NOM" character varying(300),
    "RET1_RUT" character varying(300),
    "RET1_VIN" character varying(300),
    "RET2_NOM" character varying(300),
    "RET2_RUT" character varying(300),
    "RET2_VIN" character varying(300),
    "RET3_NOM" character varying(300),
    "RET3_RUT" character varying(300),
    "RET3_VIN" character varying(300),
    "SMED_SITU" character varying(300),
    "SMED1_NOM" character varying(300),
    "SMED1_TRAT" character varying(300),
    "SMED2_NOM" character varying(300),
    "SMED2_TRAT" character varying(300),
    "SMED3_NOM" character varying(300),
    "SMED3_TRAT" character varying(300),
    "USO_BANO" character varying(300),
    "USO_PCTAMOL" character varying(300),
    "ORDEN_CURSO" integer,
    tipo_identificador_est character varying(10) DEFAULT 'RUN'::character varying NOT NULL,
    estado_fila character varying(12) NOT NULL,
    motivos text DEFAULT ''::text NOT NULL
);


--
-- Name: import_carga_2026_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.import_carga_2026 ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.import_carga_2026_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: matricula_anual; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.matricula_anual (
    id integer NOT NULL,
    estudiante_id integer NOT NULL,
    anio smallint NOT NULL,
    curso_id integer,
    tipo character varying(12) NOT NULL,
    estado character varying(15) DEFAULT 'BORRADOR'::character varying NOT NULL,
    confirmada_en timestamp with time zone,
    confirmada_por integer,
    observaciones text,
    creada_por integer,
    created_at timestamp with time zone DEFAULT now() NOT NULL,
    updated_at timestamp with time zone DEFAULT now() NOT NULL,
    version integer DEFAULT 1 NOT NULL,
    validada_en timestamp with time zone,
    validada_por integer,
    CONSTRAINT ck_matricula_confirmada CHECK ((((estado)::text <> 'CONFIRMADA'::text) OR ((confirmada_en IS NOT NULL) AND (confirmada_por IS NOT NULL)))),
    CONSTRAINT matricula_anual_anio_check CHECK (((anio >= 2024) AND (anio <= 2100))),
    CONSTRAINT matricula_anual_estado_check CHECK (((estado)::text = ANY (ARRAY[('BORRADOR'::character varying)::text, ('FICHA_GENERADA'::character varying)::text, ('FIRMADA'::character varying)::text, ('CONFIRMADA'::character varying)::text, ('ANULADA'::character varying)::text]))),
    CONSTRAINT matricula_anual_tipo_check CHECK (((tipo)::text = ANY (ARRAY[('NUEVA'::character varying)::text, ('RENOVACION'::character varying)::text])))
);


--
-- Name: matricula_anual_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.matricula_anual ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.matricula_anual_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: nota_retiro; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.nota_retiro (
    id integer NOT NULL,
    estudiante_id integer NOT NULL,
    tipo text NOT NULL,
    detalle text NOT NULL,
    vigente_desde date,
    vigente_hasta date,
    registrado_por integer,
    registrado_en timestamp with time zone DEFAULT now() NOT NULL,
    CONSTRAINT nota_retiro_tipo_check CHECK ((tipo = ANY (ARRAY['ORDEN_ALEJAMIENTO'::text, 'AUTORIZADO'::text, 'NO_AUTORIZADO'::text])))
);


--
-- Name: nota_retiro_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.nota_retiro ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.nota_retiro_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: observacion_situacion_familiar; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.observacion_situacion_familiar (
    id integer NOT NULL,
    estudiante_id integer NOT NULL,
    detalle text NOT NULL,
    vigente_desde date,
    vigente_hasta date,
    registrado_por integer,
    registrado_en timestamp with time zone DEFAULT now() NOT NULL
);


--
-- Name: observacion_situacion_familiar_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.observacion_situacion_familiar ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.observacion_situacion_familiar_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: persona; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.persona (
    id integer NOT NULL,
    tipo_identificador character varying(10) DEFAULT 'RUN'::character varying NOT NULL,
    identificador character varying(20) NOT NULL,
    nombres character varying(100) NOT NULL,
    apellidos character varying(100) NOT NULL,
    telefono character varying(20),
    telefono_alternativo character varying(20),
    correo character varying(255),
    domicilio character varying(200),
    escolaridad character varying(100),
    created_at timestamp with time zone DEFAULT now() NOT NULL,
    updated_at timestamp with time zone DEFAULT now() NOT NULL,
    version integer DEFAULT 1 NOT NULL,
    CONSTRAINT ck_persona_run CHECK ((((tipo_identificador)::text <> 'RUN'::text) OR mpaz_matricula.rut_valido((identificador)::text))),
    CONSTRAINT persona_correo_check CHECK (((correo IS NULL) OR ((correo)::text ~* '^[^@\s]+@[^@\s]+\.[^@\s]+$'::text))),
    CONSTRAINT persona_tipo_identificador_check CHECK (((tipo_identificador)::text = ANY (ARRAY[('RUN'::character varying)::text, ('IPE'::character varying)::text, ('IPA'::character varying)::text, ('OTRO'::character varying)::text])))
);


--
-- Name: persona_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.persona ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.persona_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: plantilla_autorizacion; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.plantilla_autorizacion (
    id integer NOT NULL,
    tipo character varying(15) NOT NULL,
    version smallint NOT NULL,
    texto text NOT NULL,
    aprobado_por character varying(150),
    vigente_desde date NOT NULL,
    vigente_hasta date,
    CONSTRAINT ck_plantilla_vigencia CHECK (((vigente_hasta IS NULL) OR (vigente_hasta >= vigente_desde))),
    CONSTRAINT plantilla_autorizacion_tipo_check CHECK (((tipo)::text = ANY ((ARRAY['IMAGEN'::character varying, 'CONVIVENCIA'::character varying, 'MEDICACION'::character varying, 'PIE'::character varying])::text[]))),
    CONSTRAINT plantilla_autorizacion_version_check CHECK ((version >= 1))
);


--
-- Name: plantilla_autorizacion_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.plantilla_autorizacion ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.plantilla_autorizacion_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: prescripcion; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.prescripcion (
    id integer NOT NULL,
    estudiante_id integer NOT NULL,
    autorizacion_id integer NOT NULL,
    tipo_autorizacion character varying(15) DEFAULT 'MEDICACION'::character varying NOT NULL,
    medicamento character varying(150) NOT NULL,
    dosis_cantidad numeric(8,2) NOT NULL,
    dosis_unidad character varying(20) NOT NULL,
    via character varying(30) NOT NULL,
    frecuencia character varying(100) NOT NULL,
    horario character varying(100),
    precauciones text,
    medico_nombre character varying(150),
    orden_documento_id integer NOT NULL,
    vigente_desde date NOT NULL,
    vigente_hasta date NOT NULL,
    estado character varying(20) DEFAULT 'PENDIENTE_VALIDACION'::character varying NOT NULL,
    validada_por integer,
    validada_en timestamp with time zone,
    tens_responsable_id integer,
    created_at timestamp with time zone DEFAULT now() NOT NULL,
    updated_at timestamp with time zone DEFAULT now() NOT NULL,
    version integer DEFAULT 1 NOT NULL,
    CONSTRAINT ck_prescripcion_validada CHECK ((((estado)::text <> 'VIGENTE'::text) OR ((validada_por IS NOT NULL) AND (validada_en IS NOT NULL)))),
    CONSTRAINT ck_prescripcion_vigencia CHECK ((vigente_hasta >= vigente_desde)),
    CONSTRAINT prescripcion_dosis_cantidad_check CHECK ((dosis_cantidad > (0)::numeric)),
    CONSTRAINT prescripcion_estado_check CHECK (((estado)::text = ANY (ARRAY[('PENDIENTE_VALIDACION'::character varying)::text, ('VIGENTE'::character varying)::text, ('SUSPENDIDA'::character varying)::text, ('VENCIDA'::character varying)::text]))),
    CONSTRAINT prescripcion_tipo_autorizacion_check CHECK (((tipo_autorizacion)::text = 'MEDICACION'::text))
);


--
-- Name: prescripcion_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.prescripcion ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.prescripcion_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: registros_acceso; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.registros_acceso (
    id bigint NOT NULL,
    funcionario_id integer,
    accion character varying(12) NOT NULL,
    area character varying(30),
    recurso character varying(63),
    recurso_id bigint,
    estudiante_id integer,
    detalle jsonb,
    ip inet,
    ocurrido_en timestamp with time zone DEFAULT now() NOT NULL,
    CONSTRAINT registros_acceso_accion_check CHECK (((accion)::text = ANY ((ARRAY['LEER'::character varying, 'BUSCAR'::character varying, 'DESCARGAR'::character varying, 'EXPORTAR'::character varying, 'REEMPLAZAR'::character varying, 'DENEGADO'::character varying, 'EMITIR'::character varying])::text[])))
);


--
-- Name: CONSTRAINT registros_acceso_accion_check ON registros_acceso; Type: COMMENT; Schema: mpaz_matricula; Owner: -
--

COMMENT ON CONSTRAINT registros_acceso_accion_check ON mpaz_matricula.registros_acceso IS 'Acciones auditables. EMITIR cubre la emisión de certificados (26-11-2026).';


--
-- Name: registros_acceso_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.registros_acceso ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.registros_acceso_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: requisito_documental; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.requisito_documental (
    id integer NOT NULL,
    matricula_id integer NOT NULL,
    tipo_documento character varying(30) NOT NULL,
    estado character varying(10) DEFAULT 'PENDIENTE'::character varying NOT NULL,
    documento_id integer,
    observacion text,
    registrado_por integer,
    registrado_en timestamp with time zone DEFAULT now() NOT NULL,
    updated_at timestamp with time zone DEFAULT now() NOT NULL,
    version integer DEFAULT 1 NOT NULL,
    CONSTRAINT ck_requisito_recibido CHECK ((((estado)::text <> 'RECIBIDO'::text) OR (documento_id IS NOT NULL))),
    CONSTRAINT requisito_documental_estado_check CHECK (((estado)::text = ANY (ARRAY[('RECIBIDO'::character varying)::text, ('NO_APLICA'::character varying)::text, ('PENDIENTE'::character varying)::text]))),
    CONSTRAINT requisito_documental_tipo_documento_check CHECK (((tipo_documento)::text = ANY (ARRAY[('CEDULA_IDENTIDAD'::character varying)::text, ('CERTIFICADO_NACIMIENTO'::character varying)::text, ('PODER_TERCERO'::character varying)::text, ('ORDEN_MEDICA'::character varying)::text, ('RESPALDO_SALUD'::character varying)::text, ('CERTIFICADO_PIE'::character varying)::text, ('DOCUMENTO_JUDICIAL'::character varying)::text, ('OTRO'::character varying)::text])))
);


--
-- Name: requisito_documental_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.requisito_documental ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.requisito_documental_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: restriccion_familiar; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.restriccion_familiar (
    id integer NOT NULL,
    estudiante_persona_id integer NOT NULL,
    tipo character varying(10) NOT NULL,
    descripcion text NOT NULL,
    documento_id integer,
    vigente_desde date DEFAULT CURRENT_DATE NOT NULL,
    vigente_hasta date,
    registrada_por integer,
    CONSTRAINT ck_rf_vigencia CHECK (((vigente_hasta IS NULL) OR (vigente_hasta >= vigente_desde))),
    CONSTRAINT restriccion_familiar_tipo_check CHECK (((tipo)::text = ANY (ARRAY[('JUDICIAL'::character varying)::text, ('FAMILIAR'::character varying)::text])))
);


--
-- Name: restriccion_familiar_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.restriccion_familiar ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.restriccion_familiar_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: retiro_autorizado; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.retiro_autorizado (
    id integer NOT NULL,
    estudiante_id integer NOT NULL,
    nombre character varying(150) NOT NULL,
    tipo_identificador character varying(10) DEFAULT 'RUN'::character varying NOT NULL,
    identificador character varying(20) NOT NULL,
    vinculo character varying(50) NOT NULL,
    vigente_desde date DEFAULT CURRENT_DATE NOT NULL,
    vigente_hasta date,
    CONSTRAINT ck_ra_run CHECK ((((tipo_identificador)::text <> 'RUN'::text) OR mpaz_matricula.rut_valido((identificador)::text))),
    CONSTRAINT ck_ra_vigencia CHECK (((vigente_hasta IS NULL) OR (vigente_hasta >= vigente_desde))),
    CONSTRAINT retiro_autorizado_tipo_identificador_check CHECK (((tipo_identificador)::text = ANY (ARRAY[('RUN'::character varying)::text, ('IPE'::character varying)::text, ('IPA'::character varying)::text, ('OTRO'::character varying)::text])))
);


--
-- Name: retiro_autorizado_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.retiro_autorizado ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.retiro_autorizado_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: rol; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.rol (
    id integer NOT NULL,
    codigo character varying(30) NOT NULL,
    nombre character varying(100) NOT NULL
);


--
-- Name: rol_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.rol ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.rol_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: rol_permiso; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.rol_permiso (
    rol_id integer NOT NULL,
    area character varying(30) NOT NULL,
    accion character varying(15) NOT NULL,
    CONSTRAINT rol_permiso_accion_check CHECK (((accion)::text = ANY (ARRAY[('LEER'::character varying)::text, ('CREAR'::character varying)::text, ('EDITAR'::character varying)::text, ('EXPORTAR'::character varying)::text, ('VALIDAR'::character varying)::text, ('ADMINISTRAR'::character varying)::text]))),
    CONSTRAINT rol_permiso_area_check CHECK (((area)::text = ANY ((ARRAY['GENERAL'::character varying, 'FAMILIA'::character varying, 'RETIRO'::character varying, 'SALUD'::character varying, 'PIE'::character varying, 'JUDICIAL'::character varying, 'AUTORIZACIONES'::character varying, 'MEDICACION'::character varying, 'DOCUMENTOS'::character varying, 'AUDITORIA'::character varying, 'ADMIN'::character varying, 'SITUACION_FAMILIAR'::character varying, 'EGRESO'::character varying])::text[])))
);


--
-- Name: situacion_medica; Type: TABLE; Schema: mpaz_matricula; Owner: -
--

CREATE TABLE mpaz_matricula.situacion_medica (
    id integer NOT NULL,
    estudiante_id integer NOT NULL,
    tipo character varying(10) DEFAULT 'CONDICION'::character varying NOT NULL,
    descripcion character varying(255) NOT NULL,
    en_tratamiento boolean DEFAULT false NOT NULL,
    respaldo_documento_id integer,
    vigente_desde date DEFAULT CURRENT_DATE NOT NULL,
    vigente_hasta date,
    CONSTRAINT ck_sm_vigencia CHECK (((vigente_hasta IS NULL) OR (vigente_hasta >= vigente_desde))),
    CONSTRAINT situacion_medica_tipo_check CHECK (((tipo)::text = ANY (ARRAY[('ALERGIA'::character varying)::text, ('CONDICION'::character varying)::text, ('OTRO'::character varying)::text])))
);


--
-- Name: situacion_medica_id_seq; Type: SEQUENCE; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE mpaz_matricula.situacion_medica ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME mpaz_matricula.situacion_medica_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: v_alertas_vencimiento; Type: VIEW; Schema: mpaz_matricula; Owner: -
--

CREATE VIEW mpaz_matricula.v_alertas_vencimiento AS
 SELECT 'PRESCRIPCION'::text AS origen,
    p.id AS registro_id,
    p.estudiante_id,
    p.vigente_hasta AS vence_el,
    (p.vigente_hasta < CURRENT_DATE) AS vencida
   FROM mpaz_matricula.prescripcion p
  WHERE (((p.estado)::text = ANY (ARRAY[('VIGENTE'::character varying)::text, ('PENDIENTE_VALIDACION'::character varying)::text])) AND ((p.vigente_hasta >= (CURRENT_DATE - 90)) AND (p.vigente_hasta <= (CURRENT_DATE + 30))))
UNION ALL
 SELECT 'AUTORIZACION'::text AS origen,
    a.id AS registro_id,
    a.estudiante_id,
    a.vigente_hasta AS vence_el,
    (a.vigente_hasta < CURRENT_DATE) AS vencida
   FROM mpaz_matricula.autorizacion a
  WHERE (((a.estado)::text = ANY (ARRAY[('OTORGADA'::character varying)::text, ('VENCIDA'::character varying)::text])) AND (a.revocada_en IS NULL) AND ((a.vigente_hasta >= (CURRENT_DATE - 90)) AND (a.vigente_hasta <= (CURRENT_DATE + 30))) AND (((a.tipo)::text = 'MEDICACION'::text) OR (NOT (EXISTS ( SELECT 1
           FROM mpaz_matricula.autorizacion n
          WHERE ((n.estudiante_id = a.estudiante_id) AND ((n.tipo)::text = (a.tipo)::text) AND (n.id <> a.id) AND ((n.estado)::text = 'OTORGADA'::text) AND (n.revocada_en IS NULL) AND (ROW(COALESCE(n.vigente_desde, n.fecha_firma, '0001-01-01'::date), n.id) > ROW(COALESCE(a.vigente_desde, a.fecha_firma, '0001-01-01'::date), a.id))))))));


--
-- Name: v_autorizaciones_vigentes; Type: VIEW; Schema: mpaz_matricula; Owner: -
--

CREATE VIEW mpaz_matricula.v_autorizaciones_vigentes AS
 SELECT a.estudiante_id,
    a.tipo,
    al.alcance,
    a.id AS autorizacion_id,
    a.fecha_firma,
    a.vigente_hasta
   FROM (mpaz_matricula.autorizacion a
     JOIN mpaz_matricula.autorizacion_alcance al ON (((al.autorizacion_id = a.id) AND al.otorgado)))
  WHERE (((a.estado)::text = 'OTORGADA'::text) AND (a.revocada_en IS NULL) AND ((a.vigente_desde IS NULL) OR (a.vigente_desde <= CURRENT_DATE)) AND ((a.vigente_hasta IS NULL) OR (a.vigente_hasta >= CURRENT_DATE)));


--
-- Name: v_pendientes_documentales; Type: VIEW; Schema: mpaz_matricula; Owner: -
--

CREATE VIEW mpaz_matricula.v_pendientes_documentales AS
 SELECT m.anio,
    c.nombre AS curso,
    e.id AS estudiante_id,
    e.tipo_identificador,
    e.identificador,
    e.apellido_paterno,
    e.nombres,
    r.tipo_documento,
    r.observacion,
    m.id AS matricula_id,
    m.estado AS estado_matricula
   FROM (((mpaz_matricula.requisito_documental r
     JOIN mpaz_matricula.matricula_anual m ON (((m.id = r.matricula_id) AND ((m.estado)::text <> 'ANULADA'::text))))
     JOIN mpaz_matricula.estudiante e ON ((e.id = m.estudiante_id)))
     LEFT JOIN mpaz_matricula.curso c ON ((c.id = m.curso_id)))
  WHERE ((r.estado)::text = 'PENDIENTE'::text);


--
-- Name: AspNetRoleClaims PK_AspNetRoleClaims; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula."AspNetRoleClaims"
    ADD CONSTRAINT "PK_AspNetRoleClaims" PRIMARY KEY ("Id");


--
-- Name: AspNetRoles PK_AspNetRoles; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula."AspNetRoles"
    ADD CONSTRAINT "PK_AspNetRoles" PRIMARY KEY ("Id");


--
-- Name: AspNetUserClaims PK_AspNetUserClaims; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula."AspNetUserClaims"
    ADD CONSTRAINT "PK_AspNetUserClaims" PRIMARY KEY ("Id");


--
-- Name: AspNetUserLogins PK_AspNetUserLogins; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula."AspNetUserLogins"
    ADD CONSTRAINT "PK_AspNetUserLogins" PRIMARY KEY ("LoginProvider", "ProviderKey");


--
-- Name: AspNetUserRoles PK_AspNetUserRoles; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula."AspNetUserRoles"
    ADD CONSTRAINT "PK_AspNetUserRoles" PRIMARY KEY ("UserId", "RoleId");


--
-- Name: AspNetUserTokens PK_AspNetUserTokens; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula."AspNetUserTokens"
    ADD CONSTRAINT "PK_AspNetUserTokens" PRIMARY KEY ("UserId", "LoginProvider", "Name");


--
-- Name: AspNetUsers PK_AspNetUsers; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula."AspNetUsers"
    ADD CONSTRAINT "PK_AspNetUsers" PRIMARY KEY ("Id");


--
-- Name: __EFMigrationsHistory PK___EFMigrationsHistory; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula."__EFMigrationsHistory"
    ADD CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId");


--
-- Name: administracion_medicamento administracion_medicamento_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.administracion_medicamento
    ADD CONSTRAINT administracion_medicamento_pkey PRIMARY KEY (id);


--
-- Name: alerta_revision alerta_revision_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.alerta_revision
    ADD CONSTRAINT alerta_revision_pkey PRIMARY KEY (id);


--
-- Name: anio_escolar anio_escolar_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.anio_escolar
    ADD CONSTRAINT anio_escolar_pkey PRIMARY KEY (anio);


--
-- Name: antecedente_apoyo antecedente_apoyo_estudiante_id_key; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.antecedente_apoyo
    ADD CONSTRAINT antecedente_apoyo_estudiante_id_key UNIQUE (estudiante_id);


--
-- Name: antecedente_apoyo antecedente_apoyo_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.antecedente_apoyo
    ADD CONSTRAINT antecedente_apoyo_pkey PRIMARY KEY (id);


--
-- Name: antecedente_salud antecedente_salud_estudiante_id_key; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.antecedente_salud
    ADD CONSTRAINT antecedente_salud_estudiante_id_key UNIQUE (estudiante_id);


--
-- Name: antecedente_salud antecedente_salud_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.antecedente_salud
    ADD CONSTRAINT antecedente_salud_pkey PRIMARY KEY (id);


--
-- Name: atencion_tens atencion_tens_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.atencion_tens
    ADD CONSTRAINT atencion_tens_pkey PRIMARY KEY (id);


--
-- Name: autorizacion_alcance autorizacion_alcance_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.autorizacion_alcance
    ADD CONSTRAINT autorizacion_alcance_pkey PRIMARY KEY (id);


--
-- Name: autorizacion autorizacion_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.autorizacion
    ADD CONSTRAINT autorizacion_pkey PRIMARY KEY (id);


--
-- Name: certificado_emitido certificado_emitido_folio_key; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.certificado_emitido
    ADD CONSTRAINT certificado_emitido_folio_key UNIQUE (folio);


--
-- Name: certificado_emitido certificado_emitido_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.certificado_emitido
    ADD CONSTRAINT certificado_emitido_pkey PRIMARY KEY (id);


--
-- Name: comuna comuna_nombre_key; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.comuna
    ADD CONSTRAINT comuna_nombre_key UNIQUE (nombre);


--
-- Name: comuna comuna_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.comuna
    ADD CONSTRAINT comuna_pkey PRIMARY KEY (id);


--
-- Name: constancia_egreso constancia_egreso_folio_key; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.constancia_egreso
    ADD CONSTRAINT constancia_egreso_folio_key UNIQUE (folio);


--
-- Name: constancia_egreso constancia_egreso_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.constancia_egreso
    ADD CONSTRAINT constancia_egreso_pkey PRIMARY KEY (id);


--
-- Name: contacto_emergencia contacto_emergencia_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.contacto_emergencia
    ADD CONSTRAINT contacto_emergencia_pkey PRIMARY KEY (id);


--
-- Name: curso curso_nombre_key; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.curso
    ADD CONSTRAINT curso_nombre_key UNIQUE (nombre);


--
-- Name: curso curso_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.curso
    ADD CONSTRAINT curso_pkey PRIMARY KEY (id);


--
-- Name: documento documento_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.documento
    ADD CONSTRAINT documento_pkey PRIMARY KEY (id);


--
-- Name: documento documento_ruta_almacenamiento_key; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.documento
    ADD CONSTRAINT documento_ruta_almacenamiento_key UNIQUE (ruta_almacenamiento);


--
-- Name: egreso_estudiante egreso_estudiante_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.egreso_estudiante
    ADD CONSTRAINT egreso_estudiante_pkey PRIMARY KEY (id);


--
-- Name: estudiante_persona estudiante_persona_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.estudiante_persona
    ADD CONSTRAINT estudiante_persona_pkey PRIMARY KEY (id);


--
-- Name: estudiante estudiante_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.estudiante
    ADD CONSTRAINT estudiante_pkey PRIMARY KEY (id);


--
-- Name: ficha_medica_funcionario ficha_medica_funcionario_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.ficha_medica_funcionario
    ADD CONSTRAINT ficha_medica_funcionario_pkey PRIMARY KEY (id);


--
-- Name: ficha_salud_funcionario ficha_salud_funcionario_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.ficha_salud_funcionario
    ADD CONSTRAINT ficha_salud_funcionario_pkey PRIMARY KEY (id);


--
-- Name: ficha_version ficha_version_folio_key; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.ficha_version
    ADD CONSTRAINT ficha_version_folio_key UNIQUE (folio);


--
-- Name: ficha_version ficha_version_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.ficha_version
    ADD CONSTRAINT ficha_version_pkey PRIMARY KEY (id);


--
-- Name: folio_secuencia folio_secuencia_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.folio_secuencia
    ADD CONSTRAINT folio_secuencia_pkey PRIMARY KEY (anio);


--
-- Name: funcionario funcionario_correo_key; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.funcionario
    ADD CONSTRAINT funcionario_correo_key UNIQUE (correo);


--
-- Name: funcionario funcionario_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.funcionario
    ADD CONSTRAINT funcionario_pkey PRIMARY KEY (id);


--
-- Name: funcionario_rol funcionario_rol_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.funcionario_rol
    ADD CONSTRAINT funcionario_rol_pkey PRIMARY KEY (funcionario_id, rol_id);


--
-- Name: funcionario funcionario_sso_sujeto_key; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.funcionario
    ADD CONSTRAINT funcionario_sso_sujeto_key UNIQUE (sso_sujeto);


--
-- Name: historial_cambios historial_cambios_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.historial_cambios
    ADD CONSTRAINT historial_cambios_pkey PRIMARY KEY (id);


--
-- Name: import_carga_2026 import_carga_2026_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.import_carga_2026
    ADD CONSTRAINT import_carga_2026_pkey PRIMARY KEY (id);


--
-- Name: matricula_anual matricula_anual_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.matricula_anual
    ADD CONSTRAINT matricula_anual_pkey PRIMARY KEY (id);


--
-- Name: nota_retiro nota_retiro_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.nota_retiro
    ADD CONSTRAINT nota_retiro_pkey PRIMARY KEY (id);


--
-- Name: observacion_situacion_familiar observacion_situacion_familiar_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.observacion_situacion_familiar
    ADD CONSTRAINT observacion_situacion_familiar_pkey PRIMARY KEY (id);


--
-- Name: persona persona_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.persona
    ADD CONSTRAINT persona_pkey PRIMARY KEY (id);


--
-- Name: plantilla_autorizacion plantilla_autorizacion_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.plantilla_autorizacion
    ADD CONSTRAINT plantilla_autorizacion_pkey PRIMARY KEY (id);


--
-- Name: prescripcion prescripcion_autorizacion_id_key; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.prescripcion
    ADD CONSTRAINT prescripcion_autorizacion_id_key UNIQUE (autorizacion_id);


--
-- Name: prescripcion prescripcion_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.prescripcion
    ADD CONSTRAINT prescripcion_pkey PRIMARY KEY (id);


--
-- Name: registros_acceso registros_acceso_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.registros_acceso
    ADD CONSTRAINT registros_acceso_pkey PRIMARY KEY (id);


--
-- Name: requisito_documental requisito_documental_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.requisito_documental
    ADD CONSTRAINT requisito_documental_pkey PRIMARY KEY (id);


--
-- Name: restriccion_familiar restriccion_familiar_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.restriccion_familiar
    ADD CONSTRAINT restriccion_familiar_pkey PRIMARY KEY (id);


--
-- Name: retiro_autorizado retiro_autorizado_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.retiro_autorizado
    ADD CONSTRAINT retiro_autorizado_pkey PRIMARY KEY (id);


--
-- Name: rol rol_codigo_key; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.rol
    ADD CONSTRAINT rol_codigo_key UNIQUE (codigo);


--
-- Name: rol_permiso rol_permiso_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.rol_permiso
    ADD CONSTRAINT rol_permiso_pkey PRIMARY KEY (rol_id, area, accion);


--
-- Name: rol rol_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.rol
    ADD CONSTRAINT rol_pkey PRIMARY KEY (id);


--
-- Name: situacion_medica situacion_medica_pkey; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.situacion_medica
    ADD CONSTRAINT situacion_medica_pkey PRIMARY KEY (id);


--
-- Name: autorizacion_alcance uk_alcance; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.autorizacion_alcance
    ADD CONSTRAINT uk_alcance UNIQUE (autorizacion_id, alcance);


--
-- Name: autorizacion uk_autorizacion_compuesta; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.autorizacion
    ADD CONSTRAINT uk_autorizacion_compuesta UNIQUE (id, estudiante_id, tipo);


--
-- Name: estudiante uk_estudiante_identificador; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.estudiante
    ADD CONSTRAINT uk_estudiante_identificador UNIQUE (tipo_identificador, identificador);


--
-- Name: ficha_version uk_ficha_version; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.ficha_version
    ADD CONSTRAINT uk_ficha_version UNIQUE (matricula_id, numero_version);


--
-- Name: persona uk_persona_identificador; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.persona
    ADD CONSTRAINT uk_persona_identificador UNIQUE (tipo_identificador, identificador);


--
-- Name: plantilla_autorizacion uk_plantilla; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.plantilla_autorizacion
    ADD CONSTRAINT uk_plantilla UNIQUE (tipo, version);


--
-- Name: plantilla_autorizacion uk_plantilla_tipo; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.plantilla_autorizacion
    ADD CONSTRAINT uk_plantilla_tipo UNIQUE (id, tipo);


--
-- Name: requisito_documental uk_requisito; Type: CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.requisito_documental
    ADD CONSTRAINT uk_requisito UNIQUE (matricula_id, tipo_documento);


--
-- Name: EmailIndex; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX "EmailIndex" ON mpaz_matricula."AspNetUsers" USING btree ("NormalizedEmail");


--
-- Name: IX_AspNetRoleClaims_RoleId; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX "IX_AspNetRoleClaims_RoleId" ON mpaz_matricula."AspNetRoleClaims" USING btree ("RoleId");


--
-- Name: IX_AspNetUserClaims_UserId; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX "IX_AspNetUserClaims_UserId" ON mpaz_matricula."AspNetUserClaims" USING btree ("UserId");


--
-- Name: IX_AspNetUserLogins_UserId; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX "IX_AspNetUserLogins_UserId" ON mpaz_matricula."AspNetUserLogins" USING btree ("UserId");


--
-- Name: IX_AspNetUserRoles_RoleId; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX "IX_AspNetUserRoles_RoleId" ON mpaz_matricula."AspNetUserRoles" USING btree ("RoleId");


--
-- Name: RoleNameIndex; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE UNIQUE INDEX "RoleNameIndex" ON mpaz_matricula."AspNetRoles" USING btree ("NormalizedName");


--
-- Name: UserNameIndex; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE UNIQUE INDEX "UserNameIndex" ON mpaz_matricula."AspNetUsers" USING btree ("NormalizedUserName");


--
-- Name: idx_acceso_estudiante; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX idx_acceso_estudiante ON mpaz_matricula.registros_acceso USING btree (estudiante_id, ocurrido_en);


--
-- Name: idx_acceso_funcionario; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX idx_acceso_funcionario ON mpaz_matricula.registros_acceso USING btree (funcionario_id, ocurrido_en);


--
-- Name: idx_adm_prescripcion; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX idx_adm_prescripcion ON mpaz_matricula.administracion_medicamento USING btree (prescripcion_id, administrado_en);


--
-- Name: idx_alerta_revision_en; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX idx_alerta_revision_en ON mpaz_matricula.alerta_revision USING btree (revisada_en DESC);


--
-- Name: idx_autorizacion_estudiante; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX idx_autorizacion_estudiante ON mpaz_matricula.autorizacion USING btree (estudiante_id, tipo, estado);


--
-- Name: idx_documento_estudiante; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX idx_documento_estudiante ON mpaz_matricula.documento USING btree (estudiante_id, tipo);


--
-- Name: idx_documento_matricula; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX idx_documento_matricula ON mpaz_matricula.documento USING btree (matricula_id);


--
-- Name: idx_ep_estudiante; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX idx_ep_estudiante ON mpaz_matricula.estudiante_persona USING btree (estudiante_id);


--
-- Name: idx_ep_persona; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX idx_ep_persona ON mpaz_matricula.estudiante_persona USING btree (persona_id);


--
-- Name: idx_estudiante_comuna; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX idx_estudiante_comuna ON mpaz_matricula.estudiante USING btree (comuna_id);


--
-- Name: idx_estudiante_nombre_trgm; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX idx_estudiante_nombre_trgm ON mpaz_matricula.estudiante USING gin (lower((((((nombres)::text || ' '::text) || (apellido_paterno)::text) || ' '::text) || (COALESCE(apellido_materno, ''::character varying))::text)) public.gin_trgm_ops);


--
-- Name: idx_ficha_folio; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX idx_ficha_folio ON mpaz_matricula.ficha_version USING btree (folio);


--
-- Name: idx_historial_funcionario; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX idx_historial_funcionario ON mpaz_matricula.historial_cambios USING btree (funcionario_id, cambiado_en);


--
-- Name: idx_historial_registro; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX idx_historial_registro ON mpaz_matricula.historial_cambios USING btree (tabla, registro_id, cambiado_en);


--
-- Name: idx_matricula_curso_anio; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX idx_matricula_curso_anio ON mpaz_matricula.matricula_anual USING btree (anio, curso_id, estado);


--
-- Name: idx_persona_nombre_trgm; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX idx_persona_nombre_trgm ON mpaz_matricula.persona USING gin (lower((((nombres)::text || ' '::text) || (apellidos)::text)) public.gin_trgm_ops);


--
-- Name: idx_prescripcion_estudiante; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX idx_prescripcion_estudiante ON mpaz_matricula.prescripcion USING btree (estudiante_id, estado);


--
-- Name: idx_prescripcion_vencimiento; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX idx_prescripcion_vencimiento ON mpaz_matricula.prescripcion USING btree (vigente_hasta) WHERE ((estado)::text = 'VIGENTE'::text);


--
-- Name: idx_rf_ep; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX idx_rf_ep ON mpaz_matricula.restriccion_familiar USING btree (estudiante_persona_id);


--
-- Name: idx_situacion_medica_estudiante; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX idx_situacion_medica_estudiante ON mpaz_matricula.situacion_medica USING btree (estudiante_id);


--
-- Name: ix_administracion_medicamento_corrige_a_id; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_administracion_medicamento_corrige_a_id ON mpaz_matricula.administracion_medicamento USING btree (corrige_a_id);


--
-- Name: ix_administracion_medicamento_tens_id; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_administracion_medicamento_tens_id ON mpaz_matricula.administracion_medicamento USING btree (tens_id);


--
-- Name: ix_antecedente_apoyo_documento_id; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_antecedente_apoyo_documento_id ON mpaz_matricula.antecedente_apoyo USING btree (documento_id);


--
-- Name: ix_atencion_tens_estudiante; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_atencion_tens_estudiante ON mpaz_matricula.atencion_tens USING btree (estudiante_id, atendido_en DESC);


--
-- Name: ix_atencion_tens_tens_id; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_atencion_tens_tens_id ON mpaz_matricula.atencion_tens USING btree (tens_id);


--
-- Name: ix_autorizacion_documento_id; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_autorizacion_documento_id ON mpaz_matricula.autorizacion USING btree (documento_id);


--
-- Name: ix_autorizacion_ficha_version_id; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_autorizacion_ficha_version_id ON mpaz_matricula.autorizacion USING btree (ficha_version_id);


--
-- Name: ix_autorizacion_firmante_persona_id; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_autorizacion_firmante_persona_id ON mpaz_matricula.autorizacion USING btree (firmante_persona_id);


--
-- Name: ix_autorizacion_plantilla_id_tipo; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_autorizacion_plantilla_id_tipo ON mpaz_matricula.autorizacion USING btree (plantilla_id, tipo);


--
-- Name: ix_autorizacion_revocada_registrada_por; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_autorizacion_revocada_registrada_por ON mpaz_matricula.autorizacion USING btree (revocada_registrada_por);


--
-- Name: ix_certificado_emitido_anulado_por; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_certificado_emitido_anulado_por ON mpaz_matricula.certificado_emitido USING btree (anulado_por);


--
-- Name: ix_certificado_emitido_emitido_por; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_certificado_emitido_emitido_por ON mpaz_matricula.certificado_emitido USING btree (emitido_por);


--
-- Name: ix_certificado_emitido_estudiante; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_certificado_emitido_estudiante ON mpaz_matricula.certificado_emitido USING btree (estudiante_id, anio);


--
-- Name: ix_certificado_emitido_matricula_id; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_certificado_emitido_matricula_id ON mpaz_matricula.certificado_emitido USING btree (matricula_id);


--
-- Name: ix_constancia_egreso_anulado_por; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_constancia_egreso_anulado_por ON mpaz_matricula.constancia_egreso USING btree (anulado_por);


--
-- Name: ix_constancia_egreso_egreso_id; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_constancia_egreso_egreso_id ON mpaz_matricula.constancia_egreso USING btree (egreso_id);


--
-- Name: ix_constancia_egreso_emitido_por; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_constancia_egreso_emitido_por ON mpaz_matricula.constancia_egreso USING btree (emitido_por);


--
-- Name: ix_constancia_egreso_estudiante; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_constancia_egreso_estudiante ON mpaz_matricula.constancia_egreso USING btree (estudiante_id, anio);


--
-- Name: ix_contacto_emergencia_estudiante_id; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_contacto_emergencia_estudiante_id ON mpaz_matricula.contacto_emergencia USING btree (estudiante_id);


--
-- Name: ix_documento_reemplaza_id; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_documento_reemplaza_id ON mpaz_matricula.documento USING btree (reemplaza_id);


--
-- Name: ix_documento_subido_por; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_documento_subido_por ON mpaz_matricula.documento USING btree (subido_por);


--
-- Name: ix_egreso_estudiante_anulado_por; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_egreso_estudiante_anulado_por ON mpaz_matricula.egreso_estudiante USING btree (anulado_por);


--
-- Name: ix_egreso_estudiante_corregido_por; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_egreso_estudiante_corregido_por ON mpaz_matricula.egreso_estudiante USING btree (corregido_por);


--
-- Name: ix_egreso_estudiante_estudiante_id; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_egreso_estudiante_estudiante_id ON mpaz_matricula.egreso_estudiante USING btree (estudiante_id);


--
-- Name: ix_egreso_estudiante_registrado_por; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_egreso_estudiante_registrado_por ON mpaz_matricula.egreso_estudiante USING btree (registrado_por);


--
-- Name: ix_ficha_medica_funcionario; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_ficha_medica_funcionario ON mpaz_matricula.ficha_medica_funcionario USING btree (funcionario_id, registrado_en DESC);


--
-- Name: ix_ficha_medica_funcionario_registrado_por; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_ficha_medica_funcionario_registrado_por ON mpaz_matricula.ficha_medica_funcionario USING btree (registrado_por);


--
-- Name: ix_ficha_salud_funcionario; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_ficha_salud_funcionario ON mpaz_matricula.ficha_salud_funcionario USING btree (funcionario_id, registrado_en DESC);


--
-- Name: ix_ficha_salud_funcionario_registrado_por; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_ficha_salud_funcionario_registrado_por ON mpaz_matricula.ficha_salud_funcionario USING btree (registrado_por);


--
-- Name: ix_ficha_version_escaneo_documento_id; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_ficha_version_escaneo_documento_id ON mpaz_matricula.ficha_version USING btree (escaneo_documento_id);


--
-- Name: ix_ficha_version_escaneo_subido_por; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_ficha_version_escaneo_subido_por ON mpaz_matricula.ficha_version USING btree (escaneo_subido_por);


--
-- Name: ix_ficha_version_firmante_persona_id; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_ficha_version_firmante_persona_id ON mpaz_matricula.ficha_version USING btree (firmante_persona_id);


--
-- Name: ix_ficha_version_generada_por; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_ficha_version_generada_por ON mpaz_matricula.ficha_version USING btree (generada_por);


--
-- Name: ix_ficha_version_pdf_documento_id; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_ficha_version_pdf_documento_id ON mpaz_matricula.ficha_version USING btree (pdf_documento_id);


--
-- Name: ix_ficha_version_validado_por; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_ficha_version_validado_por ON mpaz_matricula.ficha_version USING btree (validado_por);


--
-- Name: ix_funcionario_rol_rol_id; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_funcionario_rol_rol_id ON mpaz_matricula.funcionario_rol USING btree (rol_id);


--
-- Name: ix_matricula_anual_confirmada_por; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_matricula_anual_confirmada_por ON mpaz_matricula.matricula_anual USING btree (confirmada_por);


--
-- Name: ix_matricula_anual_creada_por; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_matricula_anual_creada_por ON mpaz_matricula.matricula_anual USING btree (creada_por);


--
-- Name: ix_matricula_anual_curso_id; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_matricula_anual_curso_id ON mpaz_matricula.matricula_anual USING btree (curso_id);


--
-- Name: ix_matricula_anual_estudiante_id; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_matricula_anual_estudiante_id ON mpaz_matricula.matricula_anual USING btree (estudiante_id);


--
-- Name: ix_matricula_anual_validada_por; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_matricula_anual_validada_por ON mpaz_matricula.matricula_anual USING btree (validada_por);


--
-- Name: ix_nota_retiro_estudiante; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_nota_retiro_estudiante ON mpaz_matricula.nota_retiro USING btree (estudiante_id, registrado_en DESC);


--
-- Name: ix_nota_retiro_registrado_por; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_nota_retiro_registrado_por ON mpaz_matricula.nota_retiro USING btree (registrado_por);


--
-- Name: ix_observacion_familiar_estudiante; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_observacion_familiar_estudiante ON mpaz_matricula.observacion_situacion_familiar USING btree (estudiante_id, registrado_en DESC);


--
-- Name: ix_observacion_situacion_familiar_registrado_por; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_observacion_situacion_familiar_registrado_por ON mpaz_matricula.observacion_situacion_familiar USING btree (registrado_por);


--
-- Name: ix_prescripcion_orden_documento_id; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_prescripcion_orden_documento_id ON mpaz_matricula.prescripcion USING btree (orden_documento_id);


--
-- Name: ix_prescripcion_tens_responsable_id; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_prescripcion_tens_responsable_id ON mpaz_matricula.prescripcion USING btree (tens_responsable_id);


--
-- Name: ix_prescripcion_validada_por; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_prescripcion_validada_por ON mpaz_matricula.prescripcion USING btree (validada_por);


--
-- Name: ix_requisito_documental_documento_id; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_requisito_documental_documento_id ON mpaz_matricula.requisito_documental USING btree (documento_id);


--
-- Name: ix_requisito_documental_registrado_por; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_requisito_documental_registrado_por ON mpaz_matricula.requisito_documental USING btree (registrado_por);


--
-- Name: ix_restriccion_familiar_documento_id; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_restriccion_familiar_documento_id ON mpaz_matricula.restriccion_familiar USING btree (documento_id);


--
-- Name: ix_restriccion_familiar_registrada_por; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_restriccion_familiar_registrada_por ON mpaz_matricula.restriccion_familiar USING btree (registrada_por);


--
-- Name: ix_retiro_autorizado_estudiante_id; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_retiro_autorizado_estudiante_id ON mpaz_matricula.retiro_autorizado USING btree (estudiante_id);


--
-- Name: ix_situacion_medica_respaldo_documento_id; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE INDEX ix_situacion_medica_respaldo_documento_id ON mpaz_matricula.situacion_medica USING btree (respaldo_documento_id);


--
-- Name: uk_anio_matricula_activo; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE UNIQUE INDEX uk_anio_matricula_activo ON mpaz_matricula.anio_escolar USING btree (activo_matricula) WHERE activo_matricula;


--
-- Name: uk_autorizacion_otorgada; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE UNIQUE INDEX uk_autorizacion_otorgada ON mpaz_matricula.autorizacion USING btree (estudiante_id, tipo) WHERE (((estado)::text = 'OTORGADA'::text) AND ((tipo)::text = ANY (ARRAY[('IMAGEN'::character varying)::text, ('CONVIVENCIA'::character varying)::text])));


--
-- Name: uk_autorizacion_pie_otorgada; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE UNIQUE INDEX uk_autorizacion_pie_otorgada ON mpaz_matricula.autorizacion USING btree (estudiante_id, tipo) WHERE (((estado)::text = 'OTORGADA'::text) AND ((tipo)::text = 'PIE'::text));


--
-- Name: uk_ce_orden_vigente; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE UNIQUE INDEX uk_ce_orden_vigente ON mpaz_matricula.contacto_emergencia USING btree (estudiante_id, orden) WHERE (vigente_hasta IS NULL);


--
-- Name: uk_ep_madre_padre_vigente; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE UNIQUE INDEX uk_ep_madre_padre_vigente ON mpaz_matricula.estudiante_persona USING btree (estudiante_id, parentesco) WHERE ((vigente_hasta IS NULL) AND ((parentesco)::text = ANY (ARRAY[('MADRE'::character varying)::text, ('PADRE'::character varying)::text])));


--
-- Name: uk_ep_persona_vigente; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE UNIQUE INDEX uk_ep_persona_vigente ON mpaz_matricula.estudiante_persona USING btree (estudiante_id, persona_id) WHERE (vigente_hasta IS NULL);


--
-- Name: uk_ep_principal_vigente; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE UNIQUE INDEX uk_ep_principal_vigente ON mpaz_matricula.estudiante_persona USING btree (estudiante_id) WHERE ((vigente_hasta IS NULL) AND ((tipo_apoderado)::text = 'PRINCIPAL'::text));


--
-- Name: uk_ep_secundario_vigente; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE UNIQUE INDEX uk_ep_secundario_vigente ON mpaz_matricula.estudiante_persona USING btree (estudiante_id) WHERE ((vigente_hasta IS NULL) AND ((tipo_apoderado)::text = 'SECUNDARIO'::text));


--
-- Name: uk_ficha_vigente; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE UNIQUE INDEX uk_ficha_vigente ON mpaz_matricula.ficha_version USING btree (matricula_id) WHERE ((estado)::text = 'VIGENTE'::text);


--
-- Name: uk_matricula_estudiante_anio; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE UNIQUE INDEX uk_matricula_estudiante_anio ON mpaz_matricula.matricula_anual USING btree (estudiante_id, anio) WHERE ((estado)::text <> 'ANULADA'::text);


--
-- Name: uk_ra_vigente; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE UNIQUE INDEX uk_ra_vigente ON mpaz_matricula.retiro_autorizado USING btree (estudiante_id, tipo_identificador, identificador) WHERE (vigente_hasta IS NULL);


--
-- Name: ux_egreso_estudiante_vigente; Type: INDEX; Schema: mpaz_matricula; Owner: -
--

CREATE UNIQUE INDEX ux_egreso_estudiante_vigente ON mpaz_matricula.egreso_estudiante USING btree (estudiante_id) WHERE (anulado_en IS NULL);


--
-- Name: registros_acceso trg_acceso_solo_insercion; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_acceso_solo_insercion BEFORE DELETE OR UPDATE ON mpaz_matricula.registros_acceso FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_solo_insercion();


--
-- Name: administracion_medicamento trg_adm_solo_insercion; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_adm_solo_insercion BEFORE DELETE OR UPDATE ON mpaz_matricula.administracion_medicamento FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_solo_insercion();


--
-- Name: administracion_medicamento trg_adm_validar; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_adm_validar BEFORE INSERT ON mpaz_matricula.administracion_medicamento FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_validar_administracion();


--
-- Name: antecedente_apoyo trg_antecedente_apoyo_auditoria; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_antecedente_apoyo_auditoria AFTER INSERT OR DELETE OR UPDATE ON mpaz_matricula.antecedente_apoyo FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();


--
-- Name: antecedente_apoyo trg_antecedente_apoyo_version; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_antecedente_apoyo_version BEFORE UPDATE ON mpaz_matricula.antecedente_apoyo FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_actualizar_version();


--
-- Name: antecedente_salud trg_antecedente_salud_auditoria; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_antecedente_salud_auditoria AFTER INSERT OR DELETE OR UPDATE ON mpaz_matricula.antecedente_salud FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();


--
-- Name: antecedente_salud trg_antecedente_salud_version; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_antecedente_salud_version BEFORE UPDATE ON mpaz_matricula.antecedente_salud FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_actualizar_version();


--
-- Name: atencion_tens trg_atencion_tens_solo_insercion; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_atencion_tens_solo_insercion BEFORE DELETE OR UPDATE ON mpaz_matricula.atencion_tens FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_solo_insercion();


--
-- Name: atencion_tens trg_atencion_tens_validar; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_atencion_tens_validar BEFORE INSERT ON mpaz_matricula.atencion_tens FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_validar_atencion_tens();


--
-- Name: autorizacion_alcance trg_autorizacion_alcance_auditoria; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_autorizacion_alcance_auditoria AFTER INSERT OR DELETE OR UPDATE ON mpaz_matricula.autorizacion_alcance FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();


--
-- Name: autorizacion trg_autorizacion_auditoria; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_autorizacion_auditoria AFTER INSERT OR DELETE OR UPDATE ON mpaz_matricula.autorizacion FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();


--
-- Name: autorizacion trg_autorizacion_no_delete; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_autorizacion_no_delete BEFORE DELETE ON mpaz_matricula.autorizacion FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_bloquear_delete();


--
-- Name: autorizacion trg_autorizacion_version; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_autorizacion_version BEFORE UPDATE ON mpaz_matricula.autorizacion FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_actualizar_version();


--
-- Name: certificado_emitido trg_certificado_emitido_auditoria; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_certificado_emitido_auditoria AFTER INSERT OR DELETE OR UPDATE ON mpaz_matricula.certificado_emitido FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();


--
-- Name: constancia_egreso trg_constancia_egreso_auditoria; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_constancia_egreso_auditoria AFTER INSERT OR DELETE OR UPDATE ON mpaz_matricula.constancia_egreso FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();


--
-- Name: contacto_emergencia trg_contacto_emergencia_auditoria; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_contacto_emergencia_auditoria AFTER INSERT OR DELETE OR UPDATE ON mpaz_matricula.contacto_emergencia FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();


--
-- Name: documento trg_documento_auditoria; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_documento_auditoria AFTER INSERT OR DELETE OR UPDATE ON mpaz_matricula.documento FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();


--
-- Name: documento trg_documento_no_delete; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_documento_no_delete BEFORE DELETE ON mpaz_matricula.documento FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_bloquear_delete();


--
-- Name: egreso_estudiante trg_egreso_estudiante_auditoria; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_egreso_estudiante_auditoria AFTER INSERT OR DELETE OR UPDATE ON mpaz_matricula.egreso_estudiante FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();


--
-- Name: estudiante trg_estudiante_auditoria; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_estudiante_auditoria AFTER INSERT OR DELETE OR UPDATE ON mpaz_matricula.estudiante FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();


--
-- Name: estudiante_persona trg_estudiante_persona_auditoria; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_estudiante_persona_auditoria AFTER INSERT OR DELETE OR UPDATE ON mpaz_matricula.estudiante_persona FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();


--
-- Name: estudiante_persona trg_estudiante_persona_version; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_estudiante_persona_version BEFORE UPDATE ON mpaz_matricula.estudiante_persona FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_actualizar_version();


--
-- Name: estudiante trg_estudiante_version; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_estudiante_version BEFORE UPDATE ON mpaz_matricula.estudiante FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_actualizar_version();


--
-- Name: ficha_version trg_ficha_folio; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_ficha_folio BEFORE INSERT ON mpaz_matricula.ficha_version FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_ficha_asignar_folio();


--
-- Name: ficha_medica_funcionario trg_ficha_medica_funcionario_auditoria; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_ficha_medica_funcionario_auditoria AFTER INSERT OR DELETE OR UPDATE ON mpaz_matricula.ficha_medica_funcionario FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();


--
-- Name: ficha_version trg_ficha_no_delete; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_ficha_no_delete BEFORE DELETE ON mpaz_matricula.ficha_version FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_bloquear_delete();


--
-- Name: ficha_version trg_ficha_proteger; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_ficha_proteger BEFORE UPDATE ON mpaz_matricula.ficha_version FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_ficha_proteger();


--
-- Name: ficha_salud_funcionario trg_ficha_salud_funcionario_auditoria; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_ficha_salud_funcionario_auditoria AFTER INSERT OR DELETE OR UPDATE ON mpaz_matricula.ficha_salud_funcionario FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();


--
-- Name: ficha_version trg_ficha_version_auditoria; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_ficha_version_auditoria AFTER INSERT OR DELETE OR UPDATE ON mpaz_matricula.ficha_version FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();


--
-- Name: funcionario trg_funcionario_auditoria; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_funcionario_auditoria AFTER INSERT OR DELETE OR UPDATE ON mpaz_matricula.funcionario FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();


--
-- Name: funcionario_rol trg_funcionario_rol_auditoria; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_funcionario_rol_auditoria AFTER INSERT OR DELETE OR UPDATE ON mpaz_matricula.funcionario_rol FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_funcionario_rol();


--
-- Name: historial_cambios trg_historial_solo_insercion; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_historial_solo_insercion BEFORE DELETE OR UPDATE ON mpaz_matricula.historial_cambios FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_solo_insercion();


--
-- Name: matricula_anual trg_matricula_anual_auditoria; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_matricula_anual_auditoria AFTER INSERT OR DELETE OR UPDATE ON mpaz_matricula.matricula_anual FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();


--
-- Name: matricula_anual trg_matricula_anual_version; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_matricula_anual_version BEFORE UPDATE ON mpaz_matricula.matricula_anual FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_actualizar_version();


--
-- Name: nota_retiro trg_nota_retiro_auditoria; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_nota_retiro_auditoria AFTER INSERT OR DELETE OR UPDATE ON mpaz_matricula.nota_retiro FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();


--
-- Name: observacion_situacion_familiar trg_observacion_situacion_familiar_auditoria; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_observacion_situacion_familiar_auditoria AFTER INSERT OR DELETE OR UPDATE ON mpaz_matricula.observacion_situacion_familiar FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();


--
-- Name: persona trg_persona_auditoria; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_persona_auditoria AFTER INSERT OR DELETE OR UPDATE ON mpaz_matricula.persona FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();


--
-- Name: persona trg_persona_version; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_persona_version BEFORE UPDATE ON mpaz_matricula.persona FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_actualizar_version();


--
-- Name: plantilla_autorizacion trg_plantilla_autorizacion_auditoria; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_plantilla_autorizacion_auditoria AFTER INSERT OR DELETE OR UPDATE ON mpaz_matricula.plantilla_autorizacion FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();


--
-- Name: prescripcion trg_prescripcion_auditoria; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_prescripcion_auditoria AFTER INSERT OR DELETE OR UPDATE ON mpaz_matricula.prescripcion FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();


--
-- Name: prescripcion trg_prescripcion_no_delete; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_prescripcion_no_delete BEFORE DELETE ON mpaz_matricula.prescripcion FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_bloquear_delete();


--
-- Name: prescripcion trg_prescripcion_version; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_prescripcion_version BEFORE UPDATE ON mpaz_matricula.prescripcion FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_actualizar_version();


--
-- Name: requisito_documental trg_requisito_documental_auditoria; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_requisito_documental_auditoria AFTER INSERT OR DELETE OR UPDATE ON mpaz_matricula.requisito_documental FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();


--
-- Name: requisito_documental trg_requisito_documental_version; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_requisito_documental_version BEFORE UPDATE ON mpaz_matricula.requisito_documental FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_actualizar_version();


--
-- Name: restriccion_familiar trg_restriccion_familiar_auditoria; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_restriccion_familiar_auditoria AFTER INSERT OR DELETE OR UPDATE ON mpaz_matricula.restriccion_familiar FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();


--
-- Name: retiro_autorizado trg_retiro_autorizado_auditoria; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_retiro_autorizado_auditoria AFTER INSERT OR DELETE OR UPDATE ON mpaz_matricula.retiro_autorizado FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();


--
-- Name: situacion_medica trg_situacion_medica_auditoria; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_situacion_medica_auditoria AFTER INSERT OR DELETE OR UPDATE ON mpaz_matricula.situacion_medica FOR EACH ROW EXECUTE FUNCTION mpaz_matricula.fn_auditar_cambio();


--
-- Name: matricula_anual trg_sync_matricula_estudiante; Type: TRIGGER; Schema: mpaz_matricula; Owner: -
--

CREATE TRIGGER trg_sync_matricula_estudiante AFTER INSERT OR UPDATE OF curso_id, estudiante_id ON mpaz_matricula.matricula_anual FOR EACH ROW EXECUTE FUNCTION mpaz_web.fn_sync_matricula_estudiante();


--
-- Name: AspNetRoleClaims FK_AspNetRoleClaims_AspNetRoles_RoleId; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula."AspNetRoleClaims"
    ADD CONSTRAINT "FK_AspNetRoleClaims_AspNetRoles_RoleId" FOREIGN KEY ("RoleId") REFERENCES mpaz_matricula."AspNetRoles"("Id") ON DELETE CASCADE;


--
-- Name: AspNetUserClaims FK_AspNetUserClaims_AspNetUsers_UserId; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula."AspNetUserClaims"
    ADD CONSTRAINT "FK_AspNetUserClaims_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES mpaz_matricula."AspNetUsers"("Id") ON DELETE CASCADE;


--
-- Name: AspNetUserLogins FK_AspNetUserLogins_AspNetUsers_UserId; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula."AspNetUserLogins"
    ADD CONSTRAINT "FK_AspNetUserLogins_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES mpaz_matricula."AspNetUsers"("Id") ON DELETE CASCADE;


--
-- Name: AspNetUserRoles FK_AspNetUserRoles_AspNetRoles_RoleId; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula."AspNetUserRoles"
    ADD CONSTRAINT "FK_AspNetUserRoles_AspNetRoles_RoleId" FOREIGN KEY ("RoleId") REFERENCES mpaz_matricula."AspNetRoles"("Id") ON DELETE CASCADE;


--
-- Name: AspNetUserRoles FK_AspNetUserRoles_AspNetUsers_UserId; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula."AspNetUserRoles"
    ADD CONSTRAINT "FK_AspNetUserRoles_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES mpaz_matricula."AspNetUsers"("Id") ON DELETE CASCADE;


--
-- Name: AspNetUserTokens FK_AspNetUserTokens_AspNetUsers_UserId; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula."AspNetUserTokens"
    ADD CONSTRAINT "FK_AspNetUserTokens_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES mpaz_matricula."AspNetUsers"("Id") ON DELETE CASCADE;


--
-- Name: administracion_medicamento administracion_medicamento_corrige_a_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.administracion_medicamento
    ADD CONSTRAINT administracion_medicamento_corrige_a_id_fkey FOREIGN KEY (corrige_a_id) REFERENCES mpaz_matricula.administracion_medicamento(id);


--
-- Name: administracion_medicamento administracion_medicamento_prescripcion_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.administracion_medicamento
    ADD CONSTRAINT administracion_medicamento_prescripcion_id_fkey FOREIGN KEY (prescripcion_id) REFERENCES mpaz_matricula.prescripcion(id);


--
-- Name: administracion_medicamento administracion_medicamento_tens_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.administracion_medicamento
    ADD CONSTRAINT administracion_medicamento_tens_id_fkey FOREIGN KEY (tens_id) REFERENCES mpaz_matricula.funcionario(id);


--
-- Name: antecedente_apoyo antecedente_apoyo_documento_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.antecedente_apoyo
    ADD CONSTRAINT antecedente_apoyo_documento_id_fkey FOREIGN KEY (documento_id) REFERENCES mpaz_matricula.documento(id);


--
-- Name: antecedente_apoyo antecedente_apoyo_estudiante_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.antecedente_apoyo
    ADD CONSTRAINT antecedente_apoyo_estudiante_id_fkey FOREIGN KEY (estudiante_id) REFERENCES mpaz_matricula.estudiante(id);


--
-- Name: antecedente_salud antecedente_salud_estudiante_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.antecedente_salud
    ADD CONSTRAINT antecedente_salud_estudiante_id_fkey FOREIGN KEY (estudiante_id) REFERENCES mpaz_matricula.estudiante(id);


--
-- Name: atencion_tens atencion_tens_estudiante_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.atencion_tens
    ADD CONSTRAINT atencion_tens_estudiante_id_fkey FOREIGN KEY (estudiante_id) REFERENCES mpaz_matricula.estudiante(id);


--
-- Name: atencion_tens atencion_tens_tens_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.atencion_tens
    ADD CONSTRAINT atencion_tens_tens_id_fkey FOREIGN KEY (tens_id) REFERENCES mpaz_matricula.funcionario(id);


--
-- Name: autorizacion_alcance autorizacion_alcance_autorizacion_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.autorizacion_alcance
    ADD CONSTRAINT autorizacion_alcance_autorizacion_id_fkey FOREIGN KEY (autorizacion_id) REFERENCES mpaz_matricula.autorizacion(id);


--
-- Name: autorizacion autorizacion_documento_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.autorizacion
    ADD CONSTRAINT autorizacion_documento_id_fkey FOREIGN KEY (documento_id) REFERENCES mpaz_matricula.documento(id);


--
-- Name: autorizacion autorizacion_estudiante_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.autorizacion
    ADD CONSTRAINT autorizacion_estudiante_id_fkey FOREIGN KEY (estudiante_id) REFERENCES mpaz_matricula.estudiante(id);


--
-- Name: autorizacion autorizacion_ficha_version_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.autorizacion
    ADD CONSTRAINT autorizacion_ficha_version_id_fkey FOREIGN KEY (ficha_version_id) REFERENCES mpaz_matricula.ficha_version(id);


--
-- Name: autorizacion autorizacion_firmante_persona_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.autorizacion
    ADD CONSTRAINT autorizacion_firmante_persona_id_fkey FOREIGN KEY (firmante_persona_id) REFERENCES mpaz_matricula.persona(id);


--
-- Name: autorizacion autorizacion_revocada_registrada_por_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.autorizacion
    ADD CONSTRAINT autorizacion_revocada_registrada_por_fkey FOREIGN KEY (revocada_registrada_por) REFERENCES mpaz_matricula.funcionario(id);


--
-- Name: certificado_emitido certificado_emitido_anulado_por_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.certificado_emitido
    ADD CONSTRAINT certificado_emitido_anulado_por_fkey FOREIGN KEY (anulado_por) REFERENCES mpaz_matricula.funcionario(id);


--
-- Name: certificado_emitido certificado_emitido_emitido_por_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.certificado_emitido
    ADD CONSTRAINT certificado_emitido_emitido_por_fkey FOREIGN KEY (emitido_por) REFERENCES mpaz_matricula.funcionario(id);


--
-- Name: certificado_emitido certificado_emitido_estudiante_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.certificado_emitido
    ADD CONSTRAINT certificado_emitido_estudiante_id_fkey FOREIGN KEY (estudiante_id) REFERENCES mpaz_matricula.estudiante(id);


--
-- Name: certificado_emitido certificado_emitido_matricula_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.certificado_emitido
    ADD CONSTRAINT certificado_emitido_matricula_id_fkey FOREIGN KEY (matricula_id) REFERENCES mpaz_matricula.matricula_anual(id);


--
-- Name: constancia_egreso constancia_egreso_anulado_por_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.constancia_egreso
    ADD CONSTRAINT constancia_egreso_anulado_por_fkey FOREIGN KEY (anulado_por) REFERENCES mpaz_matricula.funcionario(id);


--
-- Name: constancia_egreso constancia_egreso_egreso_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.constancia_egreso
    ADD CONSTRAINT constancia_egreso_egreso_id_fkey FOREIGN KEY (egreso_id) REFERENCES mpaz_matricula.egreso_estudiante(id);


--
-- Name: constancia_egreso constancia_egreso_emitido_por_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.constancia_egreso
    ADD CONSTRAINT constancia_egreso_emitido_por_fkey FOREIGN KEY (emitido_por) REFERENCES mpaz_matricula.funcionario(id);


--
-- Name: constancia_egreso constancia_egreso_estudiante_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.constancia_egreso
    ADD CONSTRAINT constancia_egreso_estudiante_id_fkey FOREIGN KEY (estudiante_id) REFERENCES mpaz_matricula.estudiante(id);


--
-- Name: contacto_emergencia contacto_emergencia_estudiante_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.contacto_emergencia
    ADD CONSTRAINT contacto_emergencia_estudiante_id_fkey FOREIGN KEY (estudiante_id) REFERENCES mpaz_matricula.estudiante(id);


--
-- Name: documento documento_estudiante_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.documento
    ADD CONSTRAINT documento_estudiante_id_fkey FOREIGN KEY (estudiante_id) REFERENCES mpaz_matricula.estudiante(id);


--
-- Name: documento documento_matricula_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.documento
    ADD CONSTRAINT documento_matricula_id_fkey FOREIGN KEY (matricula_id) REFERENCES mpaz_matricula.matricula_anual(id);


--
-- Name: documento documento_reemplaza_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.documento
    ADD CONSTRAINT documento_reemplaza_id_fkey FOREIGN KEY (reemplaza_id) REFERENCES mpaz_matricula.documento(id);


--
-- Name: documento documento_subido_por_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.documento
    ADD CONSTRAINT documento_subido_por_fkey FOREIGN KEY (subido_por) REFERENCES mpaz_matricula.funcionario(id);


--
-- Name: egreso_estudiante egreso_estudiante_anulado_por_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.egreso_estudiante
    ADD CONSTRAINT egreso_estudiante_anulado_por_fkey FOREIGN KEY (anulado_por) REFERENCES mpaz_matricula.funcionario(id);


--
-- Name: egreso_estudiante egreso_estudiante_corregido_por_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.egreso_estudiante
    ADD CONSTRAINT egreso_estudiante_corregido_por_fkey FOREIGN KEY (corregido_por) REFERENCES mpaz_matricula.funcionario(id);


--
-- Name: egreso_estudiante egreso_estudiante_estudiante_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.egreso_estudiante
    ADD CONSTRAINT egreso_estudiante_estudiante_id_fkey FOREIGN KEY (estudiante_id) REFERENCES mpaz_matricula.estudiante(id);


--
-- Name: egreso_estudiante egreso_estudiante_registrado_por_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.egreso_estudiante
    ADD CONSTRAINT egreso_estudiante_registrado_por_fkey FOREIGN KEY (registrado_por) REFERENCES mpaz_matricula.funcionario(id);


--
-- Name: estudiante estudiante_comuna_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.estudiante
    ADD CONSTRAINT estudiante_comuna_id_fkey FOREIGN KEY (comuna_id) REFERENCES mpaz_matricula.comuna(id);


--
-- Name: estudiante_persona estudiante_persona_estudiante_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.estudiante_persona
    ADD CONSTRAINT estudiante_persona_estudiante_id_fkey FOREIGN KEY (estudiante_id) REFERENCES mpaz_matricula.estudiante(id);


--
-- Name: estudiante_persona estudiante_persona_persona_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.estudiante_persona
    ADD CONSTRAINT estudiante_persona_persona_id_fkey FOREIGN KEY (persona_id) REFERENCES mpaz_matricula.persona(id);


--
-- Name: ficha_medica_funcionario ficha_medica_funcionario_funcionario_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.ficha_medica_funcionario
    ADD CONSTRAINT ficha_medica_funcionario_funcionario_id_fkey FOREIGN KEY (funcionario_id) REFERENCES mpaz_matricula.funcionario(id);


--
-- Name: ficha_medica_funcionario ficha_medica_funcionario_registrado_por_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.ficha_medica_funcionario
    ADD CONSTRAINT ficha_medica_funcionario_registrado_por_fkey FOREIGN KEY (registrado_por) REFERENCES mpaz_matricula.funcionario(id);


--
-- Name: ficha_salud_funcionario ficha_salud_funcionario_funcionario_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.ficha_salud_funcionario
    ADD CONSTRAINT ficha_salud_funcionario_funcionario_id_fkey FOREIGN KEY (funcionario_id) REFERENCES mpaz_matricula.funcionario(id);


--
-- Name: ficha_salud_funcionario ficha_salud_funcionario_registrado_por_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.ficha_salud_funcionario
    ADD CONSTRAINT ficha_salud_funcionario_registrado_por_fkey FOREIGN KEY (registrado_por) REFERENCES mpaz_matricula.funcionario(id);


--
-- Name: ficha_version ficha_version_escaneo_documento_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.ficha_version
    ADD CONSTRAINT ficha_version_escaneo_documento_id_fkey FOREIGN KEY (escaneo_documento_id) REFERENCES mpaz_matricula.documento(id);


--
-- Name: ficha_version ficha_version_escaneo_subido_por_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.ficha_version
    ADD CONSTRAINT ficha_version_escaneo_subido_por_fkey FOREIGN KEY (escaneo_subido_por) REFERENCES mpaz_matricula.funcionario(id);


--
-- Name: ficha_version ficha_version_firmante_persona_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.ficha_version
    ADD CONSTRAINT ficha_version_firmante_persona_id_fkey FOREIGN KEY (firmante_persona_id) REFERENCES mpaz_matricula.persona(id);


--
-- Name: ficha_version ficha_version_generada_por_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.ficha_version
    ADD CONSTRAINT ficha_version_generada_por_fkey FOREIGN KEY (generada_por) REFERENCES mpaz_matricula.funcionario(id);


--
-- Name: ficha_version ficha_version_matricula_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.ficha_version
    ADD CONSTRAINT ficha_version_matricula_id_fkey FOREIGN KEY (matricula_id) REFERENCES mpaz_matricula.matricula_anual(id);


--
-- Name: ficha_version ficha_version_pdf_documento_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.ficha_version
    ADD CONSTRAINT ficha_version_pdf_documento_id_fkey FOREIGN KEY (pdf_documento_id) REFERENCES mpaz_matricula.documento(id);


--
-- Name: ficha_version ficha_version_validado_por_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.ficha_version
    ADD CONSTRAINT ficha_version_validado_por_fkey FOREIGN KEY (validado_por) REFERENCES mpaz_matricula.funcionario(id);


--
-- Name: autorizacion fk_autorizacion_plantilla; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.autorizacion
    ADD CONSTRAINT fk_autorizacion_plantilla FOREIGN KEY (plantilla_id, tipo) REFERENCES mpaz_matricula.plantilla_autorizacion(id, tipo);


--
-- Name: prescripcion fk_prescripcion_autorizacion; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.prescripcion
    ADD CONSTRAINT fk_prescripcion_autorizacion FOREIGN KEY (autorizacion_id, estudiante_id, tipo_autorizacion) REFERENCES mpaz_matricula.autorizacion(id, estudiante_id, tipo);


--
-- Name: funcionario_rol funcionario_rol_funcionario_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.funcionario_rol
    ADD CONSTRAINT funcionario_rol_funcionario_id_fkey FOREIGN KEY (funcionario_id) REFERENCES mpaz_matricula.funcionario(id);


--
-- Name: funcionario_rol funcionario_rol_rol_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.funcionario_rol
    ADD CONSTRAINT funcionario_rol_rol_id_fkey FOREIGN KEY (rol_id) REFERENCES mpaz_matricula.rol(id);


--
-- Name: historial_cambios historial_cambios_funcionario_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.historial_cambios
    ADD CONSTRAINT historial_cambios_funcionario_id_fkey FOREIGN KEY (funcionario_id) REFERENCES mpaz_matricula.funcionario(id);


--
-- Name: matricula_anual matricula_anual_confirmada_por_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.matricula_anual
    ADD CONSTRAINT matricula_anual_confirmada_por_fkey FOREIGN KEY (confirmada_por) REFERENCES mpaz_matricula.funcionario(id);


--
-- Name: matricula_anual matricula_anual_creada_por_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.matricula_anual
    ADD CONSTRAINT matricula_anual_creada_por_fkey FOREIGN KEY (creada_por) REFERENCES mpaz_matricula.funcionario(id);


--
-- Name: matricula_anual matricula_anual_curso_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.matricula_anual
    ADD CONSTRAINT matricula_anual_curso_id_fkey FOREIGN KEY (curso_id) REFERENCES mpaz_matricula.curso(id);


--
-- Name: matricula_anual matricula_anual_estudiante_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.matricula_anual
    ADD CONSTRAINT matricula_anual_estudiante_id_fkey FOREIGN KEY (estudiante_id) REFERENCES mpaz_matricula.estudiante(id);


--
-- Name: matricula_anual matricula_anual_validada_por_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.matricula_anual
    ADD CONSTRAINT matricula_anual_validada_por_fkey FOREIGN KEY (validada_por) REFERENCES mpaz_matricula.funcionario(id);


--
-- Name: nota_retiro nota_retiro_estudiante_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.nota_retiro
    ADD CONSTRAINT nota_retiro_estudiante_id_fkey FOREIGN KEY (estudiante_id) REFERENCES mpaz_matricula.estudiante(id);


--
-- Name: nota_retiro nota_retiro_registrado_por_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.nota_retiro
    ADD CONSTRAINT nota_retiro_registrado_por_fkey FOREIGN KEY (registrado_por) REFERENCES mpaz_matricula.funcionario(id);


--
-- Name: observacion_situacion_familiar observacion_situacion_familiar_estudiante_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.observacion_situacion_familiar
    ADD CONSTRAINT observacion_situacion_familiar_estudiante_id_fkey FOREIGN KEY (estudiante_id) REFERENCES mpaz_matricula.estudiante(id);


--
-- Name: observacion_situacion_familiar observacion_situacion_familiar_registrado_por_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.observacion_situacion_familiar
    ADD CONSTRAINT observacion_situacion_familiar_registrado_por_fkey FOREIGN KEY (registrado_por) REFERENCES mpaz_matricula.funcionario(id);


--
-- Name: prescripcion prescripcion_estudiante_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.prescripcion
    ADD CONSTRAINT prescripcion_estudiante_id_fkey FOREIGN KEY (estudiante_id) REFERENCES mpaz_matricula.estudiante(id);


--
-- Name: prescripcion prescripcion_orden_documento_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.prescripcion
    ADD CONSTRAINT prescripcion_orden_documento_id_fkey FOREIGN KEY (orden_documento_id) REFERENCES mpaz_matricula.documento(id);


--
-- Name: prescripcion prescripcion_tens_responsable_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.prescripcion
    ADD CONSTRAINT prescripcion_tens_responsable_id_fkey FOREIGN KEY (tens_responsable_id) REFERENCES mpaz_matricula.funcionario(id);


--
-- Name: prescripcion prescripcion_validada_por_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.prescripcion
    ADD CONSTRAINT prescripcion_validada_por_fkey FOREIGN KEY (validada_por) REFERENCES mpaz_matricula.funcionario(id);


--
-- Name: registros_acceso registros_acceso_estudiante_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.registros_acceso
    ADD CONSTRAINT registros_acceso_estudiante_id_fkey FOREIGN KEY (estudiante_id) REFERENCES mpaz_matricula.estudiante(id);


--
-- Name: registros_acceso registros_acceso_funcionario_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.registros_acceso
    ADD CONSTRAINT registros_acceso_funcionario_id_fkey FOREIGN KEY (funcionario_id) REFERENCES mpaz_matricula.funcionario(id);


--
-- Name: requisito_documental requisito_documental_documento_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.requisito_documental
    ADD CONSTRAINT requisito_documental_documento_id_fkey FOREIGN KEY (documento_id) REFERENCES mpaz_matricula.documento(id);


--
-- Name: requisito_documental requisito_documental_matricula_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.requisito_documental
    ADD CONSTRAINT requisito_documental_matricula_id_fkey FOREIGN KEY (matricula_id) REFERENCES mpaz_matricula.matricula_anual(id);


--
-- Name: requisito_documental requisito_documental_registrado_por_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.requisito_documental
    ADD CONSTRAINT requisito_documental_registrado_por_fkey FOREIGN KEY (registrado_por) REFERENCES mpaz_matricula.funcionario(id);


--
-- Name: restriccion_familiar restriccion_familiar_documento_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.restriccion_familiar
    ADD CONSTRAINT restriccion_familiar_documento_id_fkey FOREIGN KEY (documento_id) REFERENCES mpaz_matricula.documento(id);


--
-- Name: restriccion_familiar restriccion_familiar_estudiante_persona_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.restriccion_familiar
    ADD CONSTRAINT restriccion_familiar_estudiante_persona_id_fkey FOREIGN KEY (estudiante_persona_id) REFERENCES mpaz_matricula.estudiante_persona(id);


--
-- Name: restriccion_familiar restriccion_familiar_registrada_por_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.restriccion_familiar
    ADD CONSTRAINT restriccion_familiar_registrada_por_fkey FOREIGN KEY (registrada_por) REFERENCES mpaz_matricula.funcionario(id);


--
-- Name: retiro_autorizado retiro_autorizado_estudiante_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.retiro_autorizado
    ADD CONSTRAINT retiro_autorizado_estudiante_id_fkey FOREIGN KEY (estudiante_id) REFERENCES mpaz_matricula.estudiante(id);


--
-- Name: rol_permiso rol_permiso_rol_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.rol_permiso
    ADD CONSTRAINT rol_permiso_rol_id_fkey FOREIGN KEY (rol_id) REFERENCES mpaz_matricula.rol(id);


--
-- Name: situacion_medica situacion_medica_estudiante_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.situacion_medica
    ADD CONSTRAINT situacion_medica_estudiante_id_fkey FOREIGN KEY (estudiante_id) REFERENCES mpaz_matricula.estudiante(id);


--
-- Name: situacion_medica situacion_medica_respaldo_documento_id_fkey; Type: FK CONSTRAINT; Schema: mpaz_matricula; Owner: -
--

ALTER TABLE ONLY mpaz_matricula.situacion_medica
    ADD CONSTRAINT situacion_medica_respaldo_documento_id_fkey FOREIGN KEY (respaldo_documento_id) REFERENCES mpaz_matricula.documento(id);


--
-- PostgreSQL database dump complete
--

\unrestrict emcGS6fNhWopKNCeFVbehOT5JtdDQoZcGbLy6btdOiMzjovwNm4pJSSD7d9qPn3

