# Autorización PIE en una base nueva

Después de ejecutar `01-estructura-bd.sql`, `02-programacion-pl.sql` y
`03-datos-iniciales.sql`, ejecutar `04-autorizacion-profesionales-pie.sql`
en esa misma base nueva, antes de iniciar el portal.

Este cuarto archivo admite el tipo `PIE` en las plantillas y autorizaciones,
y limita a una autorización PIE otorgada por estudiante. No carga estudiantes,
plantillas ni respuestas ficticias.

En una instalación existente se usa, en su lugar,
`../pasos/29-autorizacion-profesionales-pie.sql`. No es necesario ejecutar ambos:
son equivalentes y se pueden volver a ejecutar.

El recorrido por `database/aplicar.sh` descubre automáticamente el paso 29.
No ejecutar estos scripts en `bd_mpaz1` como parte de esta revisión.

El texto de la autorización debe ser aprobado por el colegio. Una respuesta
negativa es válida; una respuesta ausente no equivale a consentimiento.
