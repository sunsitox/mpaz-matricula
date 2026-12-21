# Política de retención de datos · Portal de Matrícula

**Estado:** **aprobada** el 9 de diciembre de 2026 por el responsable del portal (decisión tomada en la misión `mpaz_matricula`). Sustituye a la propuesta del mismo día.
**Vigente desde:** 9 de diciembre de 2026.
**Fecha de redacción:** 9 de diciembre de 2026.
**Base:** decisiones 13 a 15 del proyecto (3 de diciembre de 2026, tabla en `documentacion/proyecto/revision-ley-21719.md` §4) y la regla «5 años desde el egreso» del proyecto.
**Qué falta:** la firma de conocimiento del sostenedor (sección 8, vacía) y la designación de quien hace la revisión anual. Mientras falte la designación, la revisión la hace el responsable del portal.

---

## 1. Alcance

Esta política cubre los datos que guarda el portal de Matrícula de la Escuela Básica «Escritora Marcela Paz»:

- datos del estudiante: identificación, domicilio, comuna, nacionalidad, fecha de nacimiento;
- apoderados, contactos de emergencia y autorizaciones de retiro;
- salud, PIE y situación familiar (alergias, medicamentos, diagnósticos, apoyos);
- fichas de matrícula, sus versiones firmadas y sus PDF;
- documentos adjuntos y su estado;
- matrículas por año y sus estados;
- egresos de 8º básico, correcciones y anulaciones;
- constancias de egreso y certificados de alumno regular;
- registros de auditoría y alertas: quién entró, qué vio y qué cambió.

No cubre `bd_mpaz1` ni el sistema del colegio, y no cubre papeles que no pasan por el portal (libros de clases, actas en papel).

---

## 2. Reglas aprobadas

La fecha de referencia es **el 31 de diciembre del año de egreso** del estudiante. Si no tiene egreso, el **31 de diciembre de su último año con matrícula no anulada**.

| # | Grupo de datos | Qué se conserva | Plazo | Qué pasa al cumplirse | Fundamento |
|---|---|---|---|---|---|
| R1 | **Expediente de matrícula**: identificación, grupo familiar, apoderados, domicilio, contactos, autorizaciones y documentos de identidad | Todo, mientras el estudiante esté en el colegio | **Matrícula vigente + 5 años** desde el egreso o retiro | Se elimina el expediente. La constancia académica (R6) queda intacta | Decisión 14 |
| R2 | **Salud, PIE y situación familiar** | Todo, mientras el estudiante esté en el colegio | **Matrícula vigente + 5 años**. Si el colegio presta atenciones de salud: **15 años** desde el último registro | Se elimina o se bloquea según el tipo | Decisión 14. El plazo de 15 años es un **supuesto a confirmar**: aplica sólo si hay ficha clínica (Ley 20.584, art. 13) |
| R3 | **Medicación administrada** (registro administrativo) | Todo, mientras el estudiante esté en el colegio | **Matrícula vigente + 5 años** | Se elimina con el expediente | Decisión 14 |
| R4 | **Ficha médica del personal** | Todo, mientras dure la relación laboral | **Relación laboral + 5 años** | Se elimina | Decisión 14 |
| R5 | **Egreso de 8º básico**: año, fecha, quién registró, correcciones y anulaciones | El registro completo | **5 años desde el egreso** | Se conserva el hecho (año y folio) sin nombre ni RUN | Plan de la misión |
| R6 | **Constancia académica**: nombre, RUN, años, cursos, notas, situación final y folio de matrícula | Todo | **Permanente** | Nunca se elimina | Decisión 14: es la prueba de los estudios y el respaldo del libro de matrícula |
| R7 | **Constancias de egreso y certificados emitidos**: folio, huella, quién emitió y cuándo | Folio y huella | **Permanente** para el folio y su huella | Se borra sólo el vínculo con el estudiante; el folio y su huella se conservan para no repetir folios | Decisión 14 (constancia permanente) |
| R8 | **Auditoría**: `registros_acceso` y `historial_cambios` | Todo | **12 meses** | Se poda una vez al año | Decisión 15 |
| R9 | **Resumen técnico de alertas** (`alerta_revision`) | Todo | **12 meses** | Se poda una vez al año | Decisión 15 |
| R10 | **Usuarios y funcionarios** | Nombre, correo y rol | **Cuenta + 5 años** | Se desactiva la cuenta y se conserva el nombre que firma registros antiguos | **Supuesto a confirmar** con el sostenedor |
| R11 | **Documento reemplazado** en el expediente | Archivo inactivo y su huella | Igual que el expediente (R1) | Se elimina con el expediente | Decisión 14 |
| R12 | **Respaldos** (Neon y copias cifradas) | Copia completa | **12 meses de rotación**, más la copia de cierre de cada año | Se borra la copia más antigua al crear la nueva | **Supuesto a confirmar**: depende de las decisiones de respaldo que aún no se toman |

### 2.1. Regla de trabajo aprobada

1. **No hay borrado automático.** Un responsable revisa y borra a mano una vez al año, con respaldo cifrado previo y acta firmada.
2. Si más adelante el sostenedor pide borrado automático, se programa aparte y se prueba antes de activarlo.
3. Los plazos marcados como **supuesto a confirmar** (R2 en el tramo de 15 años, R10 y R12) se usan tal como están hasta que el sostenedor los confirme o los cambie por escrito.

> **Nota (21-12-2026):** el portal agrega la acción manual **Eliminar alumno**, al final de la pestaña General de la ficha. Solo la pueden usar Secretaría y Dirección, con motivo obligatorio, confirmación y registro en auditoría. Borra todas las filas del alumno en una transacción. Sigue siendo una acción manual: no hay borrado automático.

---

## 3. Qué queda fuera de toda eliminación

1. **Constancia académica** (R6): es permanente por decisión 14.
2. **Folios ya emitidos** (R7): el número no se reutiliza nunca.
3. **Obligación legal o del sostenedor:** libros de clases, actas de titulación y cualquier registro que la normativa o el sostenedor exija conservar. *(Supuesto: no viven en el portal y se rigen por su propia norma.)*
4. **Proceso en curso:** datos necesarios para un sumario, una investigación, un reclamo o un requerimiento de la justicia o de la autoridad. Se congelan hasta que el proceso termine, y el congelamiento se anota en el acta anual.
5. **Registros contables o financieros** del sostenedor: están fuera del portal.

---

## 4. Procedimiento de revisión anual

1. **Cuándo:** una vez al año, la primera quincena de enero. Primera revisión: **enero de 2027** (12 meses de auditoría y alertas ya cumplidos desde el inicio del portal).
2. **Quién:** el responsable que designe el sostenedor. Mientras no esté designado, el responsable del portal.
3. **Cómo:**
   1. sacar un respaldo cifrado y guardarlo fuera del servidor;
   2. listar los registros que cumplen su plazo según R1 a R11;
   3. revisar la lista con Dirección antes de borrar;
   4. borrar;
   5. escribir un acta con fecha, responsable, cantidad por regla y respaldo usado;
   6. probar que el portal sigue abriendo.
4. **Pedido de un apoderado o exalumno:** se evalúa caso a caso. Si corresponde borrar, se borra y se deja constancia. La constancia académica no se borra en ningún caso.

Este procedimiento **no está programado**: se hace a mano. El plan de la misión deja fuera de alcance cualquier borrado automático.

---

## 5. Fechas de esta política

| Hito | Fecha |
|---|---|
| Redacción de la propuesta | 9 de diciembre de 2026 |
| **Decisión y aprobación como política del portal** | **9 de diciembre de 2026** |
| Vigencia | 9 de diciembre de 2026 |
| Firma de conocimiento del sostenedor | pendiente (sección 8) |
| Designación del responsable anual | pendiente |
| Primera revisión anual | enero de 2027 |

---

## 6. Decisión registrada

| Campo | Valor |
|---|---|
| Decisión | Aprobar las reglas R1 a R12 y la regla de trabajo de la sección 2.1 |
| Quién decide | Responsable del portal, en la misión `mpaz_matricula` |
| Fecha | 9 de diciembre de 2026 |
| Plazos base | Los de las decisiones 13 a 15 (3 de diciembre de 2026) |
| Supuestos aceptados provisionalmente | R2 (15 años sólo si hay ficha clínica), R10 y R12 |
| Qué queda abierto | Firma de conocimiento del sostenedor y designación del responsable anual |

---

## 7. Efecto en el portal

El portal ya muestra el año de egreso en la ficha del alumno, en el listado y en el reporte de egresados, que es el dato que esta política necesita para contar los 5 años. No se requiere ningún cambio de código para cumplirla.

---

## 8. Firma de conocimiento del sostenedor

Esta sección se completa cuando el sostenedor revise la política. Las reglas ya están aprobadas y vigentes; esta firma deja constancia de que las conoce.

| Campo | Valor |
|---|---|
| Nombre del sostenedor o representante | |
| Cargo | |
| Institución | |
| Fecha | |
| Observaciones o cambios pedidos | |
| Firma | |

Declaro que revisé esta política y que las reglas marcadas como «supuesto a confirmar» fueron resueltas o aceptadas tal como están.

_____________________________
Firma del sostenedor o representante

---

## 9. Pendientes que dependen de una decisión

| Pendiente | Depende de |
|---|---|
| Firma de conocimiento de esta política | Sostenedor |
| Designar quién hace la revisión anual | Decisión «quién administra la base del servidor» |
| Confirmar los supuestos R2 (15 años), R10 y R12 | Sostenedor y su asesoría jurídica |
| Programar el borrado automático (hoy no se hace) | Sostenedor; fuera del alcance de esta misión |
