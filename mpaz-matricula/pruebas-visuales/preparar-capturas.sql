-- Datos de captura sobre una copia local de la base. No va a Neon.
--
-- Orden de uso:
--   1. createdb -T <base> mpaz_capturas
--   2. psql -d mpaz_capturas -f preparar-capturas.sql
--   3. CLAVE=... CUENTAS=... node preparar-cuentas.mjs   (crea la cuenta de Identity)
--   4. volver a correr el UPDATE de sso_sujeto del final: sin ese enlace la
--      sesión queda sin roles ni permisos y el portal responde «No tiene permiso».
\set ON_ERROR_STOP on
BEGIN;

-- Marca de búsqueda: el script del manual filtra por «simulaci» para no
-- fotografiar alumnos del colegio. En la copia, dos apodos de demostración
-- llevan esa palabra en el apellido.
UPDATE mpaz_matricula.estudiante SET apellido_paterno = 'Simulación'
 WHERE id IN (1, 2);

-- Cuentas de prueba: una por rol. La cuenta de ADMIN_TI ya existe.
INSERT INTO mpaz_matricula.funcionario (nombre, correo, activo) VALUES
  ('Secretaría de Prueba',  'prueba.secretaria@mpaz.cl', true),
  ('Dirección de Prueba',   'prueba.direccion@mpaz.cl',  true),
  ('Docente de Prueba',     'prueba.docente@mpaz.cl',    true),
  ('TENS de Prueba',        'prueba.tens@mpaz.cl',       true),
  ('UTP de Prueba',         'prueba.utp@mpaz.cl',        true)
ON CONFLICT (correo) DO NOTHING;

INSERT INTO mpaz_matricula.funcionario_rol (funcionario_id, rol_id, desde)
SELECT f.id, r.id, CURRENT_DATE
  FROM mpaz_matricula.funcionario f
  JOIN mpaz_matricula.rol r
    ON r.codigo = CASE f.correo
         WHEN 'prueba.secretaria@mpaz.cl' THEN 'SECRETARIA'
         WHEN 'prueba.direccion@mpaz.cl'  THEN 'DIRECCION'
         WHEN 'prueba.docente@mpaz.cl'    THEN 'DOCENTE'
         WHEN 'prueba.tens@mpaz.cl'       THEN 'TENS'
         WHEN 'prueba.utp@mpaz.cl'        THEN 'UTP'
       END
 WHERE f.correo LIKE 'prueba.%@mpaz.cl'
   AND NOT EXISTS (
     SELECT 1 FROM mpaz_matricula.funcionario_rol x
      WHERE x.funcionario_id = f.id AND x.rol_id = r.id);

COMMIT;

-- Enlace con la cuenta de Identity. Se repite después del primer ingreso de
-- cada cuenta (ver el orden al inicio del archivo).
UPDATE mpaz_matricula.funcionario f
   SET sso_sujeto = u."Id"
  FROM mpaz_matricula."AspNetUsers" u
 WHERE lower(u."Email") = lower(f.correo)
   AND (f.sso_sujeto IS NULL OR f.sso_sujeto <> u."Id");

SELECT f.correo, string_agg(r.codigo, ',') AS roles
  FROM mpaz_matricula.funcionario f
  LEFT JOIN mpaz_matricula.funcionario_rol fr ON fr.funcionario_id = f.id
  LEFT JOIN mpaz_matricula.rol r ON r.id = fr.rol_id
 GROUP BY f.correo ORDER BY f.correo;
SELECT id, nombres, apellido_paterno FROM mpaz_matricula.estudiante WHERE apellido_paterno = 'Simulación';
