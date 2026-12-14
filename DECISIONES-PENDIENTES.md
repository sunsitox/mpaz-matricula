# Decisiones pendientes del colegio

Este archivo junta las preguntas que **no puede responder quien programa**:
permisos, salud, medicación, retención de datos y datos de menores. Cada
punto está comprobado contra el código o contra la base real; lo que falta es
la decisión del establecimiento.

Se revisó el **14-12-2026**. Cuando una decisión se toma, se anota aquí la
fecha y qué se cambió en el sistema, y el punto sale de esta lista. Los puntos
3, 13 y 14 se cerraron el 14-12-2026 y están al final del archivo.

---

## 1. Segundo factor de autenticación (MFA)

**Situación.** Las cuentas tienen contraseña y nada más. ASP.NET Core Identity
trae el campo `TwoFactorEnabled` y el soporte para aplicaciones de
autenticación, pero el portal no tiene pantalla de alta, ni código de
respaldo, ni forma de recuperar el acceso si se pierde el teléfono.
Administración TI puede crear cuentas con cualquier rol y restablecer
contraseñas: quien maneje esa cuenta puede entrar como Secretaría o
Dirección.

**Pregunta.** ¿Se exige un segundo factor para Administración TI y Dirección?
¿Con aplicación de autenticación (no necesita internet ni costo) o con código
por correo? ¿Quién entrega y repone los códigos de respaldo?

**Qué se necesita para implementarlo.** Una pantalla de alta con código QR,
códigos de respaldo de un solo uso y un procedimiento de recuperación escrito.
Mientras no esté decidido, el portal **no tiene** segundo factor.

## 2. Confirmación de una segunda persona para roles sensibles

**Situación.** Hoy una sola persona con `ADMIN:ADMINISTRAR` puede asignar el
rol Dirección, TENS o UTP, y su sesión queda con esos permisos de inmediato.
El portal audita el cambio y cierra las sesiones del afectado, pero no pide la
aprobación de nadie más.

**Pregunta.** ¿El colegio quiere que asignar Dirección, TENS o UTP exija la
confirmación de una segunda persona? Si la respuesta es sí, ¿quién confirma
(Dirección, otra persona de TI, el sostenedor?) y qué pasa si esa persona no
está disponible.

**Relacionado, sin decidir.** Cuando Administración TI se agrega a sí misma un
rol con acceso a salud, medicación o datos judiciales, el portal deja un aviso
en Actividad dirigido a Dirección. No envía correo ni interrumpe a nadie: si
el colegio quiere un aviso inmediato, hay que decidir el canal (correo, aviso
en pantalla de Dirección).

## 3. Autorización de paracetamol

**Situación.** La autorización de paracetamol vive como un campo de la ficha
(`AutorizaParacetamol`) y en la copia congelada de la ficha. **No** tiene
fecha de vencimiento, no se puede revocar y el portal no avisa nada sobre
ella. Las demás autorizaciones sí tienen estado (`OTORGADA`, `RECHAZADA`,
`REVOCADA`, `VENCIDA`) y alertas de vencimiento.

**Pregunta.** ¿La autorización de paracetamol vence con el año escolar, dura
lo que dura la matrícula, o no vence mientras el apoderado no la revoque?
¿Cómo se registra una revocación (papel firmado, correo, presencial)?

**Mientras no se decida**, el manual dice lo que el sistema hace: la
autorización se marca al matricular y no se puede revocar desde el portal.

## 4. Región de la base de datos

**Situación.** La base principal es Neon, en Ohio (Estados Unidos). Ahí están
los datos de menores, incluidas salud y datos judiciales. La ficha del alumno
tarda 2,86 s porque hace 19 consultas y cada una cruza a Ohio.

**Pregunta.** ¿El colegio acepta que los datos vivan en Estados Unidos?
¿Prefiere una región más cercana (por ejemplo, São Paulo o la que ofrezca el
proveedor en Sudamérica) aun con el costo de una migración? Esto afecta la
transferencia internacional de datos que la Ley 21.719 regula desde el
15-10-2027.

## 5. Retención y poda de datos

**Situación.** La política escrita tiene 12 reglas, poda manual una vez al año
y sin borrado automático. Solo se poda el resumen técnico de alertas
(`alerta_revision`) a los 12 meses; el expediente y la auditoría no se borran.

**Pregunta.** Falta la firma de conocimiento del sostenedor y la designación
de quién hace la poda cada año. Sin esas dos cosas la política no se puede
aplicar.

## 6. Estado «validada» de la matrícula

**Situación.** La validación de Dirección se guarda en
`matricula_anual.validada_en` (con `validada_por`). La tabla `ficha_version`
tiene además `estado_validacion`, que describe la revisión de esa versión de la
ficha. Los dos datos existen y se escriben en momentos distintos.

**Decisión propuesta y ya aplicada en la documentación:** la fuente de verdad
para «matrícula validada» es `matricula_anual.validada_en`. El certificado se
emite con matrícula firmada, confirmada o con `validada_en` no nulo.

**Pregunta.** ¿El colegio confirma esa lectura? Si prefiere que la validación
se tome de la ficha y no de la matrícula, hay que cambiar el código y volver a
probar la emisión de certificados.

## 7. Versión de PostgreSQL

**Situación.** Hay tres versiones: 18 en desarrollo y en Neon, 16 en el
servidor del colegio y 16 en pruebas. Los respaldos hechos con `pg_dump` 18
incluyen `ALTER COLUMN ... SET (pg_attver=...)`, una opción de estadísticas que
la 16 no reconoce al restaurar. Se evita con `pg_dump --no-statistics`
(comprobado el 14-12-2026: el volcado queda sin esas líneas).

**Pregunta.** ¿Se estandariza todo en 16 (lo que ya tiene el servidor) o se
actualiza el servidor a 18? Actualizar el servidor exige ventana de
mantenimiento y probar la restauración. Quedarse en 16 exige generar los
respaldos con `pg_dump` de la misma versión que el destino.

## 8. Cifrado en reposo y RUT libre

**Situación.** La ficha de salud del personal (`ficha_salud_funcionario`) se
guarda sin cifrado propio: depende del cifrado del proveedor. Además, el RUT
de esa tabla se escribe como texto libre, sin la validación que sí tienen los
estudiantes.

**Pregunta.** ¿Se cifra esa tabla en la aplicación (con una clave aparte) y se
valida el RUT al guardar? Ambas cosas pueden rechazar datos que hoy se
aceptan, por eso no se cambiaron sin decisión.

## 9. Folios de ficha sin fila

**Situación.** En la base de desarrollo, el contador de folios
(`folio_secuencia`) entregó 12 números que no tienen una ficha asociada: se
generaron y la ficha no se guardó. En Neon no pasa hoy: hay cero folios y cero
fichas.

**Pregunta.** ¿Se acepta como normal (el folio se reserva al abrir el paso 8)
o el colegio exige que no existan números sin documento? Si exige lo segundo,
hay que cambiar el momento en que se reserva el folio y revisar los 12 casos.

## 10. Revisión jurídica del texto de acceso y de la privacidad

**Situación.** La pantalla de acceso y el aviso de privacidad mencionan la Ley
21.719. La fecha de entrada en vigencia es el **15-10-2027**: la Ley 21.855
(postergación, publicada el 23-11-2026) cambió la fecha original del
01-12-2026. El texto actual ya dice 15-10-2027 y es correcto, pero el resto
del texto legal no lo ha revisado un abogado.

**Pregunta.** ¿Quién revisa y firma el texto legal del portal antes de la
entrada en vigencia?

## 11. Tabla de la carga inicial 2026 (`import_carga_2026`)

**Situación.** La tabla vive \textbf{dentro} del esquema `mpaz_matricula`, no
fuera: guarda RUT, direcciones y situación médica de la carga 2026, sin
auditoría y sin disparadores. En Neon está vacía (cero filas). Sigue ahí
porque sirvió para migrar y nadie decidió su destino.

**Pregunta.** ¿Se borra al terminar la carga, se conserva solo hasta cerrar la
revisión, o se protege con permisos mientras exista? Si se conserva, ¿por
cuánto tiempo y con qué respaldo?

**Mientras no se decida**, el portal no la lee ni la escribe. Borrarla antes de
la revisión impediría repetir la carga; dejarla sin control deja datos
sensibles en una tabla que no audita.

## Decisiones tomadas el 14-12-2026

**Órdenes médicas (MAT-05).** El TENS carga la orden con los datos y, si la
tiene, el escaneo. El escaneo es **opcional**: el papel puede llegar después.
Dirección la valida con `MEDICACION:VALIDAR` y solo entonces el portal permite
registrar la dosis. Quien cargó la orden no puede validarla; el portal lo
rechaza y lo explica en pantalla. La pantalla nueva es
`/ordenes-medicas`, con la carga desde la ficha del alumno en Enfermería. El
paso 45 (`45-ordenes-medicas.sql`) hace opcional el escaneo y mueve el permiso
de validación de TENS a Dirección. **El paso 45 ya está aplicado en Neon**
(14-12-2026, con respaldo previo y cuatro comprobaciones) **y en la base del
servidor del colegio** (14-12-2026).

**Canales de la autorización de imagen.** El colegio decide mantener **una
sola respuesta** para los tres destinos (`CAPTACION_INTERNA`,
`SITIO_INSTITUCIONAL`, `REDES_SOCIALES`), para simplificar el proceso del
apoderado. El paso 7 no cambia: una pregunta y el mismo valor en los tres
alcances. Es una excepción deliberada al punto 7.2 del levantamiento, que
pedía separar la captación interna de la difusión externa. El texto que firma
el apoderado dice los tres destinos, así que la autorización cubre lo que
declara.

**Vigencia de las autorizaciones.** Se mantiene en **30 días** desde la
firma. Lo confirmó el colegio: es el plazo común en Chile para documentos que
se presentan en el trabajo, para beneficios o para trámites legales, como el
certificado de alumno regular. `RegistroFicha` conserva `AddDays(30)` y las
alertas avisan antes del vencimiento; no hay cambio de código.

---

## Cómo se usa este archivo

1. Una persona del colegio responde la pregunta por escrito.
2. Se anota aquí la fecha y la respuesta.
3. Se cambia el sistema o la documentación, con su prueba.
4. El punto se cierra y se mueve al historial de decisiones.

El detalle de lo ya decidido está en
`documentacion/proyecto/decisiones-pendientes-colegio.md`.
