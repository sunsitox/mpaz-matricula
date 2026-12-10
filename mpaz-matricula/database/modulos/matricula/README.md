# Módulo Matrícula

Esquema `mpaz_matricula`: estudiantes, personas y relaciones, matrícula anual,
ficha por pasos, apoderados, emergencia, retiro, salud, PIE, autorizaciones,
documentos y auditoría. Detalle de tablas en `CONEXION.md` (raíz de `database/`).

| Carpeta | Contenido | Cuándo se usa |
|---|---|---|
| `instalacion/` | `01-estructura-bd.sql` → `02-programacion-pl.sql` → `03-datos-iniciales.sql` → `04-autorizacion-profesionales-pie.sql`. Instalación nueva en ese orden, sobre una base vacía; iniciar el portal solo después del cuarto archivo. | Crear la base desde cero |
| `pasos/` | Scripts numerados `01`, `03`–`37` (la fuente de mantenimiento; `00` y `02` viven en `comun/` y el ejecutor corre 02 al final). | Cambios paso a paso o vía ejecutor |
| `datos-prueba/` | Sólo desarrollo: `limpiar-para-carga-manual.sql` (vacía el movimiento y conserva cursos, comunas, año escolar y usuarios, para cargar alumnos a mano), `restablecer-a-usuarios.sql` (vacía también catálogos y años) y los mocks de ejemplo. | Probar sin datos reales |

Si cambia un script de `pasos/`, actualizar la parte consolidada
correspondiente en `instalacion/` (son dos vistas del mismo contenido).

## Actualización que incorpora la autorización PIE

Antes de publicar, incluir en el commit y en el paquete el archivo
`pasos/29-autorizacion-profesionales-pie.sql` y su equivalente de instalación
`instalacion/04-autorizacion-profesionales-pie.sql`. Un archivo local sin
seguimiento de Git no llega al servidor mediante `git pull`.

En una base existente, el procedimiento de actualización debe aplicar el paso
29 con `psql -X -v ON_ERROR_STOP=1`, usando explícitamente la conexión de la
base autorizada, antes de activar la nueva versión del portal. Si falla SQL,
detener la actualización: no iniciar el portal ni anunciar éxito. No basta con
compilar/copiar la aplicación o ejecutar los bundles de EF: este cambio vive
en los scripts SQL, no en una migración de EF.

`database/aplicar.sh` descubre el paso 29 automáticamente, pero recorre también
los pasos anteriores: no usarlo como sustituto de una actualización incremental
sin revisar los efectos de esos pasos sobre una base existente.

Para comprobar este cambio, usar únicamente una instancia PostgreSQL aislada
con datos ficticios: instalar 01 → 02 → 03 → 04; comprobar también una base
previa aplicando el paso 29 y repitiéndolo para verificar que es reejecutable.
Después, crear una ficha con PIE, corregirla y comprobar que conserva el folio,
incrementa la versión, deja la anterior como `REEMPLAZADA`, mantiene una sola
`VIGENTE` y persiste los cambios. La animación de éxito requiere además una
comprobación del flujo web. Estas instrucciones no constituyen evidencia de
que las pruebas se hayan ejecutado.

No ejecutar estas comprobaciones ni cambios en `bd_mpaz1`. Para la instalación
nueva, ver también `instalacion/04-autorizacion-profesionales-pie.md`.

Documentación: `DESPLIEGUE.md` (cómo aplicar) y `CONEXION.md` (cómo se conecta
el portal), en la raíz de `database/`.
