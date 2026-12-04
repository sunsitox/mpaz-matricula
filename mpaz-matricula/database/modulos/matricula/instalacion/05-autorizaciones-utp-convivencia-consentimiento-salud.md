# Paso 30 en una base nueva

Después de `01`, `02`, `03` y `04`, ejecutar
`05-autorizaciones-utp-convivencia-consentimiento-salud.sql` en esa misma
base nueva, antes de iniciar el portal.

Hace dos cosas: da `AUTORIZACIONES:EDITAR` a UTP y Convivencia (revocar
autorización del apoderado con motivo) y agrega el tipo `CONSENTIMIENTO_SALUD`
(consentimiento médico adolescente de consultorio, 5° a 8° básico,
sensibilidad `SALUD`).

En una instalación existente se usa, en su lugar,
`../pasos/30-autorizaciones-utp-convivencia-consentimiento-salud.sql`.
No ejecutar ambos: son equivalentes y re-ejecutables.

El consentimiento lo sube quien tenga `DOCUMENTOS:CREAR` + `SALUD`
(hoy SECRETARÍA). UTP puede verlo (`SALUD:LEER`); Convivencia no tiene
`SALUD:LEER`, así que no lo ve hasta que el colegio lo autorice.
