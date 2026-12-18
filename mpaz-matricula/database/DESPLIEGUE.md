# Despliegue del esquema

`aplicar.sh` aplica `comun/pasos/00` (rol), los pasos de cada módulo indicado
(`--modulo`, repetible; `--todos` para todos; por defecto `matricula`) en
orden numérico, y al final `comun/pasos/02` (Identity). El prefijo indica el
paso; no hay que decidir cuál va primero. El orden importa: 02 corre último
porque otros pasos pre-sellan el historial de migraciones de EF.

Con `--neon` se adapta a una base Neon (opción histórica; ya no es la base
principal): sin `CREATE ROLE`, omite 00 y 04 y deja el `search_path` por defecto
en la base.

| Paso | Archivo | Qué hace | Obligatorio |
|---|---|---|---|
| 00 | `comun/pasos/00-rol-aplicacion.sql` | Crea el rol `mpaz_app` y deja el `search_path` de la base en `mpaz_matricula, public`. | Sí (se omite con `--neon`) |
| 01 | `modulos/matricula/pasos/01-ddl-institucional.sql` | Crea el esquema `mpaz_matricula` con las 27 tablas, funciones, vistas y triggers del DDL. | Sí |
| 03 | `modulos/matricula/pasos/03-permisos-iniciales.sql` | Carga la matriz propuesta de `rol_permiso`. | Sólo con `--con-permisos` y aprobación del colegio |
| 04 | `modulos/matricula/pasos/04-privilegios-aplicacion.sql` | Otorga los privilegios mínimos del rol `mpaz_app`. | Sí (se omite con `--neon`) |
| 05 | `modulos/matricula/pasos/05-anio-escolar.sql` | Crea `anio_escolar` (un solo año activo para matrícula) y activa el año más reciente con matrículas. | Sí |
| 06 | `modulos/matricula/pasos/06-validacion-matricula.sql` | Agrega fecha y responsable de validación institucional. Trae su propio `SET search_path`. | Sí |
| 07 | `modulos/matricula/pasos/07-search-path-funciones.sql` | Fija el `search_path` dentro de cada función, para que los triggers no dependan de la sesión que los dispara. Re-ejecutable. | Sí |
| 08 | `modulos/matricula/pasos/08-certificados-emitidos.sql` | Crea `certificado_emitido`: folio único y hash del código por cada certificado de alumno regular emitido. | Sí |
| 09 | `modulos/matricula/pasos/09-auditar-funcionario.sql` | Agrega el trigger de auditoría a `funcionario`. | Sí |
| 10 | `modulos/asistencia/pasos/10-ddl-asistencia.sql` | Crea el esquema `mpaz_asistencia` (11 tablas + 9 enums del equipo de asistencia). | Sí, si se usa ese módulo |
| 11 | `modulos/matricula/pasos/11-cursos-letras-a-b.sql` | Completa el catálogo de 20 cursos con letras A/B. | Sí |
| 12 | `modulos/matricula/pasos/12-alertas-vencimiento.sql` | Actualiza la vista `v_alertas_vencimiento` (MAT-17). | Sí |
| 13 | `modulos/matricula/pasos/13-alertas-revision.sql` | Crea `alerta_revision` y su vista para la revisión automática de alertas. | Sí |
| 14 | `modulos/matricula/pasos/14-roles-johan-*.sql` | Deja operativos Secretaría, Dirección, Inspectoría y PIE. | Sí |
| 15 | `modulos/matricula/pasos/15-roles-utp-convivencia-tens.sql` | Crea UTP y Convivencia y completa TENS (medicación). | Sí |
| 16 | `modulos/matricula/pasos/16-salida-al-bano.sql` | Agrega `antecedente_salud.sale_al_bano`. | Sí |
| 17 | `modulos/matricula/pasos/17-notas-retiro-fichas-medicas.sql` | Crea `nota_retiro` y `ficha_medica_funcionario`. | Sí |
| 18 | `modulos/matricula/pasos/18-curso-parvularia.sql` | Curso único «Parvularia». | Sí |
| 19 | `modulos/matricula/pasos/19-auditoria-leer.sql` | Da `AUDITORIA:LEER` a Dirección e Inspectoría. | Sí |
| 20 | `modulos/matricula/pasos/20-firmante-certificado.sql` | Persiste el firmante del certificado. | Sí |
| 21 | `modulos/matricula/pasos/21-observaciones-familiares.sql` | Crea `observacion_situacion_familiar` y el área `SITUACION_FAMILIAR`. | Sí |
| 22 | `modulos/matricula/pasos/22-conservacion-alertas.sql` | Poda `alerta_revision` a 12 meses. | Sí |
| 23 | `modulos/matricula/pasos/23-curso-prekinder-kinder.sql` | Pre-kínder y Kínder separados, sin letra. | Sí |
| 24 | `modulos/matricula/pasos/24-retiro-utp-convivencia.sql` | Las notas de retiro las escriben UTP y Convivencia. | Sí |
| 25 | `modulos/matricula/pasos/25-ficha-salud-funcionario.sql` | Crea `ficha_salud_funcionario`. | Sí |
| 26 | `modulos/matricula/pasos/26-auditar-ficha-salud-funcionario.sql` | Auditoría de la ficha de salud del personal. | Sí |
| 27 | `modulos/matricula/pasos/27-admin-ti-sin-alumnos.sql` | Quita a ADMIN_TI el acceso al expediente del alumno. | Sí |
| 28 | `modulos/matricula/pasos/28-accion-emitir-en-registros-acceso.sql` | Agrega `EMITIR` al CHECK de `registros_acceso`. | Sí |
| 29 | `modulos/matricula/pasos/29-autorizacion-profesionales-pie.sql` | Autoriza el tipo PIE para profesionales no pedagogos. | Sí |
| 30 | `modulos/matricula/pasos/30-autorizaciones-utp-convivencia-consentimiento-salud.sql` | UTP/Convivencia editan Autorizaciones + `CONSENTIMIENTO_SALUD` (consultorio 5° a 8°). | Sí |
| 31 | `modulos/matricula/pasos/31-atencion-tens-evolucion.sql` | Libro TENS: fecha, alumno, motivo y tratamiento aplicado (solo TENS activo, solo-inserción). | Sí |
| 32 | `modulos/matricula/pasos/32-egreso-estudiante.sql` | Crea `egreso_estudiante`: un egreso vigente por alumno, con año, fecha y funcionario. | Sí |
| 33 | `modulos/matricula/pasos/33-egreso-anulacion.sql` | Agrega anulación y corrección del egreso, con motivo, responsable y fecha. | Sí |
| 34 | `modulos/matricula/pasos/34-egreso-permiso-auditoria.sql` | Área de permiso `EGRESO` y trigger de auditoría de `egreso_estudiante`. | Sí |
| 35 | `modulos/matricula/pasos/35-constancia-egreso.sql` | Crea `constancia_egreso`: folio único, egreso que la respalda, firmante y marca de provisional. | Sí |
| 36 | `modulos/matricula/pasos/36-indices-llaves-foraneas.sql` | Índice para las 47 llaves foráneas que no tenían: el portal revisaba tablas completas al cambiar un alumno, curso o documento. | Sí |
| 37 | `modulos/matricula/pasos/37-auditoria-tablas-sensibles.sql` | Auditoría en `ficha_medica_funcionario`, `nota_retiro`, `observacion_situacion_familiar` y `certificado_emitido`. | Sí |
| 38 | `modulos/matricula/pasos/38-egreso-direccion-y-exportar.sql` | Dirección registra, corrige y anula el egreso; el CSV de egresados pide `EGRESO:EXPORTAR`. | Sí |
| 39 | `modulos/matricula/pasos/39-acceso-salud-judicial-por-rol.sql` | Equipo PIE ve salud; Inspectoría deja de ver salud, judicial y medicación. | Sí |
| 40 | `modulos/matricula/pasos/40-pie-sin-libro-medicacion.sql` | Corrige el paso 39: Equipo PIE no ve el libro de medicación, sólo salud. | Sí |
| 41 | `modulos/matricula/pasos/41-inspectoria-exportar-egreso.sql` | Inspectoría descarga el CSV de egresados (`EGRESO:EXPORTAR`). | Sí |
| 42 | `modulos/matricula/pasos/42-correcciones-atencion-tens.sql` | El TENS corrige el motivo y el tratamiento de sus atenciones. La base conserva cada versión. | Sí |
| 43 | `modulos/matricula/pasos/43-comunas-chile.sql` | Carga las 346 comunas del país. | Sí |
| 44 | `modulos/matricula/pasos/44-auditoria-configuracion.sql` | Audita `rol`, `rol_permiso` y `anio_escolar`. | Sí |
| 45 | `modulos/matricula/pasos/45-ordenes-medicas.sql` | Escaneo opcional de la orden médica; `MEDICACION:VALIDAR` pasa de TENS a Dirección. | Sí |
| 46 | `modulos/matricula/pasos/46-retiro-por-nombre.sql` | `retiro_autorizado.identificador` deja de ser obligatorio. | Sí |
| 02 | `comun/pasos/02-identidad.sql` | Crea las 7 tablas de ASP.NET Identity y el historial de migraciones en `mpaz_matricula`. Corre ÚLTIMO. | Sí, salvo que se use el bundle de EF Core |

Los datos de prueba están en `modulos/matricula/datos-prueba/` y **no** se
aplican en producción. 

Una instalación nueva también recibe los pasos 32 a 35 por las copias
consolidadas `instalacion/07-egreso-estudiante.sql`,
`08-egreso-anulacion.sql`, `09-egreso-permiso-auditoria.sql` y
`10-constancia-egreso.sql`, y los pasos 36 y 37 por
`instalacion/11-indices-llaves-foraneas.sql` y
`instalacion/12-auditoria-tablas-sensibles.sql`, el paso 38 por
`instalacion/13-egreso-direccion-y-exportar.sql`, el paso 39 por
`instalacion/14-acceso-salud-judicial-por-rol.sql`, el paso 40 por
`instalacion/15-pie-sin-libro-medicacion.sql` y el paso 41 por
`instalacion/16-inspectoria-exportar-egreso.sql`. El paso 42 corresponde a
`instalacion/17-correcciones-atencion-tens.sql`. Aplique el paso 42 antes de
actualizar el portal con la edición del historial de Enfermería.

Estado: la base en uso es el PostgreSQL 16 local del servidor del colegio
(`mpaz`, esquema `mpaz_matricula`). El registro `paso_aplicado` llega al paso
46 y sus efectos están aplicados: 52 disparadores y 347 comunas (las 346 del
país más «Nos», ya existente). Los pasos 43 y 44 se aplicaron con respaldo
previo el 17-12-2026.

### Identity y emisor SSO: dos bundles, no uno

El proyecto tiene tres contextos de datos (`MatriculaDbContext`, `CuentasDbContext`
y `SsoDbContext`), así que cada bundle declara el suyo. `deploy/build-release.sh`
genera los dos y los deja junto al release:

```bash
# Dominio + Identity (tb las tablas AspNet* viven en mpaz_matricula)
./efbundle --connection 'Host=...;Database=...;Username=...'

# Esquema neutral mpaz_auth: lo crea la migración y agrega las tablas de OpenIddict.
# Sólo se aplica si el colegio usa el login único.
./efbundle-sso --connection 'Host=...;Database=...;Username=...'
```

Sin `--context`, `dotnet ef` aborta con «More than one DbContext was found».
Ambos bundles son idempotentes: sobre una base ya instalada informan «No
migrations were applied».
`restablecer-a-usuarios.sql` vacía todo el movimiento
y deja sólo usuarios (funcionarios, sus roles y cuentas): sin fichas ni nada
más. Después hay que reconfigurar año escolar, cursos y plantillas desde el
portal.

## Instalación nueva: tres partes separadas

Crear una base vacía desde el administrador de PostgreSQL y conectarse a ella.
Ejecutar completos, en este orden, usando pgAdmin, otro cliente PostgreSQL o psql:

| Orden | Archivo | Contenido |
|---|---|---|
| 1 · BD | `modulos/matricula/instalacion/01-estructura-bd.sql` | Esquema, extensión pg_trgm, tablas institucionales e Identity, claves, índices, vistas y comentarios. Sin carga de datos. |
| 2 · PL | `modulos/matricula/instalacion/02-programacion-pl.sql` | Funciones PL/pgSQL, triggers, validaciones RUN dependientes de funciones y seguridad del rol de aplicación. |
| 3 · Datos | `modulos/matricula/instalacion/03-datos-iniciales.sql` | Perfiles institucionales, historial técnico EF Core y recuperación de años existentes. Sin estudiantes ni cuentas. |

```bash
psql -X -v ON_ERROR_STOP=1 -U postgres -d mpaz_matricula -f modulos/matricula/instalacion/01-estructura-bd.sql
psql -X -v ON_ERROR_STOP=1 -U postgres -d mpaz_matricula -f modulos/matricula/instalacion/02-programacion-pl.sql
psql -X -v ON_ERROR_STOP=1 -U postgres -d mpaz_matricula -f modulos/matricula/instalacion/03-datos-iniciales.sql
```

Los tres archivos son SQL PostgreSQL sin variables ni metacomandos de psql.
No crean ni cambian automáticamente la conexión de base. La estructura no es
una migración: usar sólo sobre una base vacía. No ejecutar la app hasta terminar
las tres partes, ya que PL agrega restricciones que dependen de funciones.
Cada parte usa su propia transacción; si una falla, detenerse y revisar el error.

PL requiere permisos administrativos. Crea `mpaz_app` sin contraseña si no existe;
configurar su credencial por un canal seguro antes de iniciar el portal. Si existe,
conserva su contraseña. No se guardan claves en los archivos.

En Datos, la matriz de permisos está desactivada con `IF FALSE THEN`: cambiar
únicamente ese valor a TRUE cuando el colegio la apruebe. El año escolar no se
fija por calendario: configúrelo desde el portal. Los datos ficticios siguen
separados en `modulos/matricula/datos-prueba/` y no se ejecutan en producción.

Estos archivos son para PostgreSQL: dbdiagram puede no admitir vistas, índices
especiales, extensión o restricciones. PL y Datos no se importan como diagrama.
Para una representación exacta en dbdiagram se requiere DBML aparte.

Los scripts de `pasos/` son la fuente de mantenimiento. Si cambian, actualice
la parte consolidada correspondiente en `instalacion/`. No ejecutar ambos
recorridos sobre la misma instalación.

### Alternativa: aplicar por pasos a una base vacía ya creada

Con el ejecutor existente:

```bash
cd mpaz-matricula/database

PGPASSWORD='<clave admin>' ./aplicar.sh mpaz_matricula \
  --clave-app '<clave de mpaz_app>' \
  --con-permisos          # omitir hasta que el colegio apruebe la matriz
```

Equivale a `comun/pasos/00`, después en orden `modulos/matricula/pasos/01`,
`03` (opcional), `05`, `06` y `07`, después `comun/pasos/02` y al final el paso
de privilegios `04`, que necesita las tablas `AspNet*` de Identity.

Para sumar el emisor SSO, aplicar además la migración de `SsoDbContext`
(`dotnet ef migrations script --context SsoDbContext`) y dar permisos a
`mpaz_app` sobre el esquema `mpaz_auth`.

El año con `activo_matricula = true` es el único que usa el módulo de Matrícula.
Se cambia desde **Configuración → Año escolar** (Secretaría o Dirección), no por
fecha del sistema.

Si las tablas de Identity se aplican con el bundle de EF Core
(`efbundle --connection '...'`), usar `--sin-identidad` para no duplicar el paso.

Para varios módulos en la misma base:

```bash
./aplicar.sh mpaz --todos --neon --clave-app '...'     # todo Neon
./aplicar.sh mpaz --modulo asistencia --modulo notas    # sólo algunos
```

## Orden en el artefacto de despliegue

`deploy/build-release.sh` copia `comun/` y todos los módulos (sólo
`instalacion/` y `pasos/`, sin `datos-prueba/` ni la plantilla) en `database/`
del release, así que en el servidor los pasos quedan disponibles con la misma
numeración:

```bash
/opt/mpaz-matriculas/releases/<release>/database/aplicar.sh mpaz_matricula ...
```

## Neon (histórico)

Neon ya no es la base principal ni la usa la aplicación. Se conserva esta nota
para consultar la copia anterior: proyecto `mpaz-database`, rama principal, base
única `mpaz`; cada módulo vivía en su esquema y los JOIN entre módulos funcionan
directo.

| Esquema (en `mpaz`) | Contenido | Cómo se creó |
|---|---|---|
| `mpaz_matricula` | Dominio (01, 05, 06, 07) + Identity (7 tablas `AspNet*`, vía `comun/02`) + datos del desarrollo (889 filas, año 2027 activo) + 03 | `CREATE DATABASE mpaz` + pasos, migración con triggers de usuario pausados |
| `mpaz_asistencia` | 11 tablas + 9 enums + `ck_alumno_en_curso`, vacío (sin datos que migrar) | Volcado de esquema desde la base `mpaz_asistencia`; guardado como `modulos/asistencia/pasos/10-ddl-asistencia.sql` |

Adaptaciones respecto al recorrido local (Neon no permite `CREATE ROLE` por
SQL y el dueño `neondb_owner` ya tiene todos los derechos sobre sus bases):

- Se omite `comun/pasos/00-rol-aplicacion.sql` (no hay rol `mpaz_app` en Neon).
  En su lugar: `ALTER DATABASE mpaz SET search_path = mpaz_matricula, public`.
- Se omite `modulos/matricula/pasos/04-privilegios-aplicacion.sql` (otorga
  sobre `mpaz_app`); sin ese rol no aplica.
- Se omite `03-permisos-iniciales.sql` hasta que el colegio apruebe la matriz
  (igual que en local).
- `pg_trgm` se instaló con `CREATE EXTENSION` explícito.
- Las bases antiguas (`mpaz_matricula`, `mpaz_auth`, `mpaz_asistencia`) ya se
  eliminaron tras verificar el portal contra `mpaz`.

Las aplicaciones se conectaban con el rol `neondb_owner` con una sola cadena:
`Default` (base `mpaz`); `Auth` apunta a la misma base y existe por si algún
despliegue separa las cuentas. Las claves van en user-secrets en desarrollo
(`ConnectionStrings:Default`, `ConnectionStrings:Auth`) y en variables de
entorno en el servidor; nunca en archivos versionados. Se aceptan en formato
palabra-clave de Npgsql (`Host=...;Database=...`) o como URI tal como la
entrega Neon (`postgresql://...`); `AddPersistencia` normaliza la URI sola,
porque Npgsql no la entiende directo. Compartir las claves de DataProtection
entre sistemas es lo que falta para el login único (misma cookie válida en
todos).
