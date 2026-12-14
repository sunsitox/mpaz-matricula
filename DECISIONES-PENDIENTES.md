# Decisiones pendientes del colegio

Este archivo junta las preguntas que **no puede responder quien programa**:
permisos, salud, medicación, retención de datos y datos de menores. Cada
punto está comprobado contra el código o contra la base real; lo que falta es
la decisión del establecimiento.

Se revisó el **14-12-2026**. Cuando una decisión se toma, se anota aquí la
fecha y qué se cambió en el sistema, y el punto sale de esta lista.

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

## 3. Separación de funciones en medicación

**Situación comprobada en el código.**

- El portal **no tiene** pantalla para crear ni para validar una
  prescripción. No existe ninguna acción con `MEDICACION:VALIDAR`. Las
  prescripciones se cargan por base de datos.
- Solo el TENS registra la dosis (`MEDICACION:CREAR`), y un disparador de la
  base exige rol TENS vigente.
- Por lo tanto, hoy la misma persona que administra la dosis no valida la
  orden: la orden viene de afuera del portal. Pero tampoco hay un registro de
  quién la cargó.

**Pregunta.** ¿Quién carga la orden médica en el sistema y con qué respaldo
(documento escaneado, folio)? ¿Se exige que la valide otra persona distinta de
quien administra? Si el colegio quiere esa separación, hay que definir los
roles y después construir la pantalla.

## 4. Autorización de paracetamol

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

## 5. Región de la base de datos

**Situación.** La base principal es Neon, en Ohio (Estados Unidos). Ahí están
los datos de menores, incluidas salud y datos judiciales. La ficha del alumno
tarda 2,86 s porque hace 19 consultas y cada una cruza a Ohio.

**Pregunta.** ¿El colegio acepta que los datos vivan en Estados Unidos?
¿Prefiere una región más cercana (por ejemplo, São Paulo o la que ofrezca el
proveedor en Sudamérica) aun con el costo de una migración? Esto afecta la
transferencia internacional de datos que la Ley 21.719 regula desde el
15-10-2027.

## 6. Retención y poda de datos

**Situación.** La política escrita tiene 12 reglas, poda manual una vez al año
y sin borrado automático. Solo se poda el resumen técnico de alertas
(`alerta_revision`) a los 12 meses; el expediente y la auditoría no se borran.

**Pregunta.** Falta la firma de conocimiento del sostenedor y la designación
de quién hace la poda cada año. Sin esas dos cosas la política no se puede
aplicar.

## 7. Estado «validada» de la matrícula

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

## 8. Versión de PostgreSQL

**Situación.** Hay tres versiones: 18 en desarrollo, 16 en el servidor del
colegio y 16 en pruebas. Los respaldos hechos con 18 incluyen sentencias
(`pg_attver`) que la versión 16 no reconoce al restaurar.

**Pregunta.** ¿Se estandariza todo en 16 (lo que ya tiene el servidor) o se
actualiza el servidor a 18? Actualizar el servidor exige ventana de
mantenimiento y probar la restauración. Quedarse en 16 exige generar los
respaldos con `pg_dump` de la misma versión que el destino.

## 9. Cifrado en reposo y RUT libre

**Situación.** La ficha de salud del personal (`ficha_salud_funcionario`) se
guarda sin cifrado propio: depende del cifrado del proveedor. Además, el RUT
de esa tabla se escribe como texto libre, sin la validación que sí tienen los
estudiantes.

**Pregunta.** ¿Se cifra esa tabla en la aplicación (con una clave aparte) y se
valida el RUT al guardar? Ambas cosas pueden rechazar datos que hoy se
aceptan, por eso no se cambiaron sin decisión.

## 10. Folios de ficha sin fila

**Situación.** El contador de folios (`folio_secuencia`) entregó 12 números
que no tienen una ficha asociada: se generaron y la ficha no se guardó.

**Pregunta.** ¿Se acepta como normal (el folio se reserva al abrir el paso 8)
o el colegio exige que no existan números sin documento? Si exige lo segundo,
hay que cambiar el momento en que se reserva el folio y revisar los 12 casos.

## 11. Revisión jurídica del texto de acceso y de la privacidad

**Situación.** La pantalla de acceso y el aviso de privacidad mencionan la Ley
21.719. La fecha de entrada en vigencia es el **15-10-2027**: la Ley 21.855
(postergación, publicada el 23-11-2026) cambió la fecha original del
01-12-2026. El texto actual ya dice 15-10-2027 y es correcto, pero el resto
del texto legal no lo ha revisado un abogado.

**Pregunta.** ¿Quién revisa y firma el texto legal del portal antes de la
entrada en vigencia?

## 12. Documentos y análisis de archivos

**Situación.** `documento.estado_analisis` existe, pero el portal **no tiene
antivirus**: el archivo se valida por extensión y por firma real (que sea un
PDF o una imagen de verdad) y queda en `PENDIENTE`. No hay análisis de
contenido ni malicioso.

**Pregunta.** ¿El colegio exige antivirus en la carga de documentos? Si sí,
hay que decidir si se instala uno en el servidor o se usa un servicio externo,
y eso agrega un tercero que recibe archivos con datos de menores.

---

## Cómo se usa este archivo

1. Una persona del colegio responde la pregunta por escrito.
2. Se anota aquí la fecha y la respuesta.
3. Se cambia el sistema o la documentación, con su prueba.
4. El punto se cierra y se mueve al historial de decisiones.

El detalle de lo ya decidido está en
`documentacion/proyecto/decisiones-pendientes-colegio.md`.
