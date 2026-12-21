# Portal de Matrícula · Escuela Básica Escritora Marcela Paz

Aplicación web para digitalizar la matrícula y el expediente de los alumnos del
colegio. Reemplaza la ficha de papel y las planillas Excel por un registro
único, con folio, versiones y trazabilidad de cada acceso.

## Propósito

El colegio recibe la matrícula en papel y la guarda en planillas separadas por
área. Eso duplica datos, pierde el historial de cambios y deja los datos
sensibles (salud, PIE, situación judicial) al alcance de cualquiera que abra el
archivo. El portal resuelve tres cosas:

1. **Un solo registro por alumno y año**, con folio y una copia congelada de la
   ficha firmada.
2. **Acceso por rol y por área**: cada funcionario ve sólo lo que su cargo
   permite, y cada lectura o cambio queda auditado.
3. **Documentos oficiales con validación**: certificado de alumno regular con
   folio, QR y consulta pública del código.

El apoderado no tiene cuenta: entrega los datos en la escuela y Secretaría los
digita.

## Qué incluye

- **Ficha de matrícula en 8 pasos**, con borrador por paso y guardado en la base
  al confirmar el paso 8, validación de RUN, IPE e IPA, renovación anual y
  corrección con motivo y versión nueva.
- **Expediente del alumno**: documentos, autorizaciones, retiros, salud, PIE y
  situación familiar, por pestañas según el rol.
- **Certificados** con folio, vigencia de 30 días y validación pública.
- **Medicación TENS**: el TENS carga la orden médica, Dirección la valida y sólo
  entonces se registra la dosis.
- **Egreso de 8.º básico** (con corrección, anulación y constancia en una sola
  ventana), **eliminación de alumnos** con motivo y auditoría (solo Secretaría
  y Dirección), reportes, exportaciones CSV, alertas de vencimiento y panel de
  inicio.
- **Administración**: cuentas, roles, permisos y año escolar.
- **Auditoría**: acceso y cambios en tablas sólo de inserción.

## Cómo está construido

| Capa | Proyecto | Responsabilidad |
| --- | --- | --- |
| Dominio | `MarcelaPaz.Domain` | Entidades, enums, validación de RUN/IPE/IPA y reglas de negocio |
| Infraestructura | `MarcelaPaz.Infrastructure` | EF Core, Identity, OpenIddict, generación de PDF y QR |
| Presentación | `MarcelaPaz.Web` | Controladores MVC, vistas Razor y servicios de aplicación |
| Pruebas | `MarcelaPaz.Tests` | 307 pruebas xUnit |

- **Framework:** ASP.NET Core MVC sobre .NET 10, renderizado en el servidor.
- **Base de datos:** PostgreSQL 16 local en el servidor del colegio; esquema
  `mpaz_matricula` con 46 tablas.
- **Documentos:** PDF con QuestPDF y QR con QRCoder.
- **Despliegue:** servicio `systemd` detrás de un túnel de Cloudflare, con
  Docker Compose como alternativa.

La regla de diseño es una: la capa Web no conoce el proveedor de datos. Los
permisos viven en la base (`rol`, `funcionario_rol`, `rol_permiso`) y se
traducen a políticas `Permiso:AREA:ACCION`.

## Estructura del repositorio

```text
mpaz-matricula/
  MarcelaPaz.Domain/          entidades y reglas
  MarcelaPaz.Infrastructure/  datos, Identity, PDF
  MarcelaPaz.Web/             portal
  tests/MarcelaPaz.Tests/     307 pruebas xUnit
  database/                   scripts SQL por paso e instalación completa
  docker/                     empaquetado con Docker Compose
  deploy/                     servicio systemd y script de release
documentacion/                documentación técnica, manual y base de datos
```

## Cómo ejecutarlo

Requisitos: SDK de .NET 10 y PostgreSQL (16 o superior).

```bash
cd mpaz-matricula
dotnet build MarcelaPaz.Matriculas.slnx
dotnet test  MarcelaPaz.Matriculas.slnx
```

Para levantar el portal hace falta una base con el esquema aplicado y la cadena
de conexión configurada. Los pasos están en
[`mpaz-matricula/database/CONEXION.md`](mpaz-matricula/database/CONEXION.md) y
[`mpaz-matricula/database/DESPLIEGUE.md`](mpaz-matricula/database/DESPLIEGUE.md).

La vía más rápida para probar todo junto es Docker:

```bash
cd mpaz-matricula/docker
cp .env.example .env      # complete las claves
docker compose up -d --build
```

El portal queda en `http://127.0.0.1:5101`. Detalle en
[`mpaz-matricula/docker/README-docker.md`](mpaz-matricula/docker/README-docker.md).

## Documentación

| Documento | Contenido |
| --- | --- |
| [`documentacion/modulo-matricula/documentacion-tecnica.md`](documentacion/modulo-matricula/documentacion-tecnica.md) | Arquitectura, procesos, modelo de datos, seguridad y operación |
| [`documentacion/manual-usuarios/`](documentacion/manual-usuarios/) | Manual de uso por rol |
| [`documentacion/base-de-datos/`](documentacion/base-de-datos/) | Cada tabla, vista y función del esquema |
| [`documentacion/README.md`](documentacion/README.md) | Índice de toda la documentación |

## Despliegue

El portal se publica en `https://matricula.empaz.cl` con un túnel de Cloudflare
y el servicio systemd `mpaz-matricula.service`. El release es inmutable: cada
versión queda en `_servidor/publicaciones/` y el enlace `_servidor/actual`
apunta a la vigente. Los runbooks están en
[`documentacion/operacion/`](documentacion/operacion/).

## Datos personales

El sistema opera con datos de menores, incluidos datos de salud y situación
judicial. Queda cubierto por la Ley 19.628 y, desde el 15-10-2027, por la Ley
21.719. Las pruebas y los datos de ejemplo son ficticios. No se versionan datos
reales de alumnos.

## Estado

El sistema está implementado y publicado. La última publicación (21-12-2026)
corresponde al commit `58cc34a`. El servidor tiene respaldo diario
local de la base y de los archivos, con retención de 14 días y restauración
de la base probada el 18-12-2026; la base de datos vive en
`/srv/mpaz-data/postgresql/16/main`, las fuentes de los PDF están instaladas y
las claves del usuario del servidor y de PostgreSQL se rotaron el 18-12-2026.
Queda pendiente conversar con el colegio sobre la copia externa cifrada: si
ya tienen un mecanismo o no la consideran necesaria, no se configura. Cloudflare
Access se descartó para esta etapa.
