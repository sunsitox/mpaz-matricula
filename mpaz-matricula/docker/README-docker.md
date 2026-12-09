# Entrega final con Docker · Portal de Matrícula MPAZ

Empaquetado reproducible: la aplicación corre en su propia imagen y PostgreSQL 16
se inicializa solo con el DDL institucional, las tablas de Identity y el historial de
migraciones en el esquema `mpaz_matricula`, los datos mock y los permisos mínimos del
rol de aplicación.

## Requisito

Docker Engine 24+ con el plugin `compose` en el equipo donde se ejecutará:

```bash
docker --version
docker compose version
```

No se necesita .NET ni PostgreSQL instalados en el host.

## Puesta en marcha

```bash
cd mpaz-matricula/docker
cp .env.example .env
docker compose up -d --build
docker compose ps
```

La base se carga **solo la primera vez**, cuando el volumen `datos-db` está vacío.
Orden de carga: `00-rol-app.sh` → `01-ddl-institucional.sql` →
`02-identidad-auth.sql` → `03-datos-mock.sql` → `04-datos-gestion-expediente.sql`
→ `05-privilegios-app.sql` → `06-anio-escolar.sql`.

La aplicación queda en:

```text
http://127.0.0.1:5101
```

## Credenciales

El compose no trae contraseñas por defecto: `docker compose` se detiene si `.env`
no define `CLAVE_POSTGRES` y `CLAVE_APP`. Genere claves aleatorias antes del
primer arranque (por ejemplo `openssl rand -base64 24`).

| Elemento | Variable en `.env` |
| --- | --- |
| Base | `mpaz_matricula` |
| Dominio público del portal | `ALLOWED_HOSTS` (obligatorio; no se acepta `*`) |
| Rol de la aplicación | `mpaz_app` / `CLAVE_APP` |
| Superusuario PostgreSQL | `postgres` / `CLAVE_POSTGRES` |
| Cuenta de funcionario | se crea una por persona desde el portal, no se publica ninguna |

`Seguridad__ContrasenaInicial` (`CLAVE_INICIAL`) sólo se usa cuando ya existen
funcionarios sin cuenta de Identity: se define para el primer arranque y se
retira enseguida. En producción el portal aborta si detecta una de las claves
que alguna vez estuvieron en el repositorio.

El rol `mpaz_app` lo crea `db-init/00-rol-app.sh` con la clave de `.env` (no hay
contraseña fija en el repositorio). Como los scripts de `db-init` corren sólo con
el volumen vacío, cambiar `CLAVE_APP` después del primer arranque no actualiza el
rol: hágalo con `ALTER ROLE mpaz_app PASSWORD '...'` o recree el volumen.

El expediente documental se guarda en el volumen `documentos`
(`Documentos__RutaBase=/datos/documentos`), fuera de la imagen: sobrevive a los
`docker compose up --build`. La medicación (MAT-05) está habilitada con
`Medicacion__Habilitada=true` por orden expresa (25-11-2026); el protocolo escrito del colegio sigue pendiente.

## Exposición pública

El contenedor publica solo en loopback. Para Internet, apuntar el túnel de
Cloudflare a `http://127.0.0.1:5101` con Cloudflare Access delante.

El inicio de sesión usa cookie `Secure`, así que debe probarse por HTTPS
(dominio del colegio o túnel), no por `http://IP:5101`.

`ALLOWED_HOSTS` debe listar el dominio público (por ejemplo
`matriculas.mpaz.cl`). Sin esa variable el portal sólo acepta `localhost` y
`127.0.0.1`, y responde 400 al resto de los encabezados `Host`.

## Operación

```bash
# registros
docker compose logs -f app
docker compose logs -f db

# reiniciar solo la aplicación
docker compose restart app

# respaldo de la base
docker compose exec -T db pg_dump -U postgres -F c mpaz_matricula > respaldo.dump

# restaurar en una base limpia
docker compose exec -T db createdb -U postgres mpaz_matricula_restaurada
docker compose exec -T db pg_restore -U postgres -d mpaz_matricula_restaurada < respaldo.dump

# volver a sembrar desde cero (BORRA los datos del volumen)
docker compose down -v
docker compose up -d --build
```

### Cuentas de funcionarios

1. Primer arranque: defina `CLAVE_INICIAL` en `.env` solo si ya existen
   funcionarios sin cuenta de Identity; el portal las crea al partir.
2. Cada funcionario entra y cambia la clave temporal de inmediato
   (el portal lo exige y cierra las demás sesiones).
3. Retire `CLAVE_INICIAL` del `.env` y reinicie (`docker compose restart app`).
4. Las cuentas siguientes las crea un `ADMIN_TI` desde
   Administración → Funcionarios, una por persona, nunca compartidas
   (la auditoría guarda `funcionario_id`).

### Verificar una restauración

```bash
docker compose exec -T db psql -U postgres -d mpaz_matricula_restaurada -c \
  "SELECT count(*) FROM mpaz_matricula.estudiante;"
docker compose exec -T db psql -U postgres -d mpaz_matricula_restaurada -c \
  "SELECT count(*) FROM mpaz_matricula.matricula_anual;"
```

Después abra el portal, entre con su cuenta y revise panel, ficha de un
alumno y `/Alertas`. Si todo cuadra, la copia sirve; si no, conserve el dump
anterior y repita la ventana.

### Programar el respaldo

El compose no programa nada solo: agende el `pg_dump` en el programador del
servidor (cron o Programador de tareas) y copie el `.dump` fuera del equipo
(disco externo o almacenamiento del colegio). Sin copia externa, un respaldo
en el mismo disco no protege ante falla del equipo.

## Contenido del release

```text
docker/
├── Dockerfile              imagen multi-stage (SDK 10 → runtime ASP.NET 10)
├── docker-compose.yml      app + PostgreSQL 16 con healthchecks
├── .env.example            credenciales visibles y editables
├── README-docker.md        este documento
└── db-init/                scripts cargados en el primer arranque
```

La aplicación **no** aplica migraciones al arrancar: el esquema queda
determinado por estos scripts, igual que en el servidor del colegio.

## Limitaciones conocidas

- Los datos mock son ficticios; sirven para revisar pantallas y flujos.
- El PDF necesita las fuentes del sistema; la imagen `aspnet:10.0` ya incluye
  fuentes DejaVu, pero conviene probar la generación dentro del contenedor.
- `Seguridad__ContrasenaInicial` existe solo para sembrar las cuentas mock;
  retirarla cuando el colegio cree sus propias cuentas.
