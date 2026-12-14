# Portal de Matrícula MPAZ — Documento de presentación

**Escuela Básica «Escritora Marcela Paz» · Dirección**
Versión 1.3 · 14-12-2026 (revisado contra el código y la base)

---

## 1. Para qué sirve este documento

Reunir en un solo lugar **qué está construido**, **qué falta** y, sobre todo,
**qué necesitamos que Dirección decida** para cerrar el portal. La idea es que la
reunión termine con respuestas concretas y no con una nueva lista de dudas.

Al final de cada sección hay una marca:

- **[LISTO]** ya está implementado y probado.
- **[DECISIÓN]** requiere una respuesta del colegio.
- **[DATO]** requiere que el colegio entregue un documento o información.
- **[NUESTRO]** queda de nuestro lado, no depende del colegio.

---

## 2. Resumen ejecutivo

El portal está **funcionando y desplegado en el servidor del colegio**: cubre el ciclo
completo de matrícula, desde el asistente de ocho pasos hasta el certificado de alumno
regular y el egreso de 8º básico, con auditoría de cada acción y control de acceso por rol. Todavía **no tiene
dominio público**: se publica en cuanto se habilite el hostname del túnel y quede
protegido con Cloudflare Access (sección 8.1).

Lo que falta para cerrarlo no es desarrollo: son **5 decisiones pendientes del colegio**
(de las 10 de la sección 6, cinco ya están acordadas ✅) y **6 documentos o datos** que
solo Dirección puede aprobar o entregar. Con eso resuelto quedan cuatro entregables
nuestros: documentación de base de datos, despliegue con respaldo programado y
carga de alumnos reales (sección 8.1); el manual de uso ya está entregado y la
integración con el login único del colegio queda como fase posterior (sección 10).

**Lo que pedimos hoy:** revisar la sección 6 (decisiones) y la sección 7 (datos),
y salir de la reunión con una respuesta para cada punto.

---

## 3. Qué es el portal

Una aplicación web para que el colegio matricule sin papeles duplicados y con
trazabilidad: quién inscribió, quién corrigió, quién firmó, quién validó y cuándo.

| Módulo | Qué resuelve | Estado |
|---|---|---|
| 01 · Acceso y sesión | Login por correo institucional, bloqueo por intentos, cierre de sesión | **[LISTO]** |
| 02 · Ficha de matrícula | Asistente de 8 pasos con revisión final y folio | **[LISTO]** |
| 03 · Estudiantes y expediente | Búsqueda, ficha por pestañas, documentos, autorizaciones, firma, confirmación, corrección con historial y anulación | **[LISTO]** |
| 04 · Enfermería (TENS) | Identidad, alertas de salud y contactos; registro de atenciones y dosis, y corrección de las propias | **[LISTO]** |
| 05 · Alertas y reportes | Vencimientos, reporte de matrículas y faltantes con exportación CSV | **[LISTO]** |
| 06 · Fichas médicas del personal | Ficha de salud del personal, reservada a UTP y Dirección | **[LISTO]** (campos oficiales **[DATO]**) |
| 07 · Funcionarios y roles | Alta de cuentas, clave temporal, activar/desactivar, cierre de rol | **[LISTO]** |
| 08 · Certificados | Emisión con folio, QR y código de verificación pública | **[LISTO]** |
| 09 · Configuración | Año escolar de matrícula y su periodo | **[LISTO]** |
| 10 · Egreso de 8º básico | Registro, corrección y anulación del egreso; constancia con folio; reporte y CSV de egresados | **[LISTO]** |
| 11 · Transversal | Auditoría, exportaciones, integridad de datos | **[LISTO]** (respaldos programados: **[NUESTRO]**) |

**Evidencia disponible para mostrar en la reunión:**

- 297 pruebas automatizadas en verde (14-12-2026) y un script que las corre y
  muestra el checklist por módulo (`scripts/pruebas-automatizadas.bat`).
- Documentación técnica de 40 páginas con 15 diagramas (arquitectura 4+1, modelo
  de datos, estados, seguridad y operación).
- Plan de pruebas con 89 casos: 75 ejecutados y 14 pendientes, de medicación TENS
  y de la firma tras corregir una ficha.

---

## 4. Lo que ya está resuelto y no vuelve a la mesa

Para no repetir acuerdos ya tomados:

- La matrícula la **crea y formaliza Secretaría**; Dirección lee, valida y exporta.
- **UTP y Convivencia** son perfiles separados.
- El certificado lo firma **Dirección** (subrogante, cargo «Director») y su
  formato está aprobado.
- Los **documentos obligatorios** se retiraron del alcance: se definen caso a caso.
- La **conservación de datos** no se planifica: por ley se conservan.
- La autorización de **paracetamol** vive en la ficha y la responde el apoderado.
- **Todos los cursos llevan letra A o B**, incluidos Pre-kínder y Kínder
  (`PK A`, `PK B`, `K A`, `K B`): son 20 cursos en total, de parvularia a 8º básico.

---

## 5. Cómo se ve el cierre

```
   HOY                      DECISIONES           ENTREGA FINAL
    │                            │                     │
    ▼                            ▼                     ▼
 Portal funcionando  ──►  5 decisiones + 6 datos ──► Manual, BD y despliegue
 (11 módulos)               (sección 6 y 7)          (sección 8)
```

Sin las decisiones de la sección 6 el portal **funciona igual**, pero queda con
textos marcados «pendiente de aprobación» y sin protocolo de medicación vigente.

---

## 6. Decisiones que necesitamos de Dirección

Cada fila trae una **propuesta por defecto** ya aplicada en desarrollo. Si el
colegio no responde, se queda esa propuesta; si responde otra cosa, se cambia.

| # | Decisión | Propuesta por defecto | Qué pasa si no se responde |
|---|---|---|---|
| 1 | **Matriz de permisos** que regirá en la base del colegio | La del repositorio (`documentacion/proyecto/roles-permisos-actuales.md`) | Las pantallas responden «sin permiso» tras el login |
| 2 | **Firma del protocolo de medicación TENS** (MAT-05) y qué hacer si no hay TENS | La información del TENS ya está recibida y la medicación está habilitada por orden expresa desde el 25-11-2026 | El registro de dosis y la corrección de atenciones quedan sin respaldo firmado |
| 3 | **Textos legales** de las autorizaciones de imagen y convivencia | Texto actual marcado «Pendiente de aprobación (Dirección)», versión 1 | Se firma un texto que no está aprobado formalmente |
| 4 | **Observaciones de situación familiar** | ✅ **ACORDADO: se mantiene sin adjuntos** (pedido de Convivencia y UTP) | — |
| 5 | **Ficha médica del personal** | ✅ **ACORDADO: se mantiene la ficha general** de «Personal» | — |
| 6 | **Ley 21.719**: aviso de privacidad y derechos de acceso/rectificación | Revisión con 7 brechas detectadas (`documentacion/proyecto/revision-ley-21719.md`) | Riesgo legal desde el 15-10-2027 |
| 7 | **Membrete del certificado** | ✅ **ACORDADO: el formato actual está bien** | — |
| 8 | **Login único (SSO)**: ¿la web del colegio pasa a ser el login principal? | El portal queda como está y se integra después | Cada sistema mantiene su propia clave (ver sección 8.3) |
| 9 | **Registro público de matrícula** | ✅ **ACORDADO: no se habilita**; el registro lo hace el colegio, no los apoderados | — |
| 10 | **Esquema `mpaz_web`** (web antigua, fuera del proyecto) | ✅ **ACORDADO: no se toca**; solo `mpaz_matricula` es parte del proyecto | — |

Aparte de estas diez, el archivo `DECISIONES-PENDIENTES.md` de la raíz del
repositorio reúne las preguntas técnicas que también esperan respuesta: segundo
factor, confirmación de una segunda persona, vencimiento de la autorización de
paracetamol, región de la base, retención y poda, versión de PostgreSQL, cifrado
de la ficha de salud del personal, folios sin ficha, revisión jurídica del texto
legal y destino de la tabla de la carga 2026. Ninguna bloquea la operación de
hoy; todas cambian el sistema cuando se respondan.

### Tabla de accesos por rol (decisión 1, matriz vigente en `documentacion/proyecto/roles-permisos-actuales.md`)

Cada funcionario ve sólo lo que su rol permite; todo acceso queda registrado.

| Rol | Puede hacer | No puede hacer |
|---|---|---|
| Secretaría | Crear y editar matrículas y fichas, subir documentos, confirmar y anular, exportar listados; ver salud, antecedentes judiciales y notas de retiro (solo lectura) | Escribir notas de retiro, validar, ver PIE, situación familiar o medicación, administrar cuentas |
| Dirección | Ver todo el expediente, validar matrícula y documentos, exportar, ver fichas médicas del personal y notas de retiro (solo lectura) | Crear o editar matrículas y notas de retiro, revocar autorizaciones |
| Inspectoría | Ver datos generales, familia, autorizaciones, documentos, notas de retiro y situación familiar; editar General y Familia; registrar el egreso de 8º y descargar el CSV de egresados | Ver PIE, salud, medicación, judicial o la sección Actividad; crear o confirmar matrículas, escribir notas de retiro, validar o exportar |
| PIE | Ver datos generales, familia, PIE, documentos y salud (solo lectura) | Ver judicial, autorizaciones, retiro o medicación; ninguna escritura |
| UTP | Ver todo el expediente y exportar; escribir notas de retiro y observaciones de situación familiar; ver fichas médicas del personal | Crear matrículas, validar, revocar autorizaciones |
| Convivencia | Ver datos generales, familia, retiro, autorizaciones y documentos; escribir notas de retiro y observaciones de situación familiar | Ver salud, PIE, judicial o medicación; crear matrículas |
| TENS | Ver identidad, curso, alertas de salud, medicación y contactos en el panel de Enfermería; registrar atenciones y dosis con orden vigente; corregir el motivo y el tratamiento de sus propias atenciones | Entrar a Certificados o Alertas de vencimiento; ver PIE, judicial, autorizaciones o retiro; editar el expediente, validar o exportar |
| Docente | Ver el listado y los datos mínimos del alumno | Ver familia, salud, retiro, PIE, judicial, autorizaciones, documentos o medicación |
| Administración TI | Crear y gestionar cuentas y roles, revisar la auditoría | Ver fichas de alumnos o datos clínicos |

---

## 7. Datos y documentos que debe entregar el colegio

| # | Qué | Para qué | Quién |
|---|---|---|---|
| 1 | Firma del protocolo TENS | Respaldar el registro de dosis y la corrección de atenciones | Dirección |
| 2 | Ficha médica oficial del personal, por secciones | Completar el módulo 06 | Dirección / UTP |
| 3 | Textos definitivos de autorizaciones (imagen y convivencia) | Reemplazar el texto «pendiente de aprobación» | Dirección |
| 4 | Dato identificatorio del colegio para el membrete | Certificado de alumno regular | Dirección |
| 5 | Usuarios reales y sus roles (o el listado de funcionarios) | Cargar cuentas y permisos en la base del colegio | Dirección / Secretaría |
| 6 | Texto exacto y firma de la constancia de egreso | Quitar la marca «provisional» del PDF | Dirección |

---

## 8. Lo que queda de nuestro lado

### 8.1 Entregables pendientes

| Entregable | Estado | Qué falta |
|---|---|---|
| Manual de uso (Secretaría y Dirección) | **Listo** | `documentacion/manual-usuarios/manual-usuarios.pdf` |
| Documentación técnica | **Listo** | `documentacion/modulo-matricula/documentacion-tecnica.pdf` |
| Documentación de base de datos | **Listo** | `documentacion/base-de-datos/documentacion-base-de-datos.pdf` |
| Despliegue y respaldo | Parcial | Prueba de restauración desde cero |
| Carga de alumnos reales | Pendiente | Ejecutar la limpieza y cargar el listado del colegio |

### 8.2 Cobertura de pruebas

- 297 pruebas automatizadas cubren los módulos 02, 03, 05, 06, 08 y 10.
- **Sin prueba automatizada:** 01 (Identity), 04 (triggers PL/pgSQL), 07
  (`UserManager`) y 09 (SQL crudo). Se probaron a mano; falta automatizarlos.
- **Plan manual:** 14 casos pendientes, de medicación TENS y de la firma tras
  corregir una ficha.

### 8.3 Integración con el login del colegio (SSO)

Revisión hecha el 27-11-2026 sobre la base de Neon, **sin modificar nada**:

| Esquema | Qué contiene | Observación |
|---|---|---|
| `mpaz_web` | Web del colegio (Django): `core_usuario` con 23 usuarios y `auth_user` con 6 | Dos padrones que solo coinciden en 3 correos |
| `mpaz_auth` | Servidor OpenID Connect (OpenIddict) | Solo el cliente de prueba del prototipo |
| `mpaz_matricula` | Portal de matrícula | Hoy queda 1 funcionario: la cuenta de Administración TI. Las 7 cuentas de prueba se borraron el 14-12-2026 |

Hallazgos que condicionan la integración:

- **10 de 23** contraseñas de `core_usuario` están en texto plano o son muy
  cortas: hay que sanearlas antes de un login único.
- De los 10 funcionarios que había en la revisión, **8 existían en
  `core_usuario`** por correo y **ninguno** en `auth_user`.
- El portal ya emite tokens OIDC (`EmisorSso`), así que la pieza existe; falta
  invertir el sentido: que la web autentique y el portal consuma.
- **Falta decidir:** ¿`core_usuario` o `auth_user` es el padrón oficial?

**Propuesta:** login único por OpenID Connect, con la web como fuente de
identidad y el portal como cliente; los permisos del portal siguen siendo
locales. Antes hay que definir el padrón, sanear las claves y cargar los
funcionarios reales del colegio.

---

## 9. Marco legal y riesgos

- Hoy rige la **Ley 19.628**; la **Ley 21.719** entra en vigencia el **15-10-2027**
  (fecha fijada por la Ley 21.855). El portal ya trata datos de niños, niñas y
  adolescentes, que son categoría especial.
- El portal **no expone datos reales de alumnos** en pruebas ni documentación:
todo lo que se muestra es ficticio.
- Riesgo principal si no se aprueba el aviso de privacidad: incumplimiento
  normativo desde la fecha de vigencia, no un problema técnico.

---

## 10. Plan de cierre propuesto

| Fase | Contenido | Depende de |
|---|---|---|
| 1 | Cerrar las 5 decisiones pendientes (1, 2, 3, 6 y 8) y recibir los 6 datos | Dirección |
| 2 | Documentación de base de datos (el manual de uso ya está listo) | Nosotros |
| 3 | Carga de alumnos reales y prueba de restauración | Colegio + nosotros |
| 4 | Login único con la web del colegio | Decisión 8 y saneamiento de claves |

---

## 11. Anexos

- `documentacion/modulo-matricula/documentacion-tecnica.md` — arquitectura
  completa con diagramas.
- `documentacion/proyecto/plan-pruebas-portal-mpaz.xlsx` — plan de pruebas con su estado.
- `documentacion/proyecto/decisiones-pendientes-colegio.md` — detalle de cada decisión.
- `documentacion/proyecto/roles-permisos-actuales.md` — matriz de permisos vigente.
- `documentacion/proyecto/revision-ley-21719.md` — brechas de protección de datos.

---

## 12. Cómo usar este documento en la reunión

1. Mostrar los módulos 02, 03 y 08 en vivo.
2. Recorrer la tabla de la sección 6 y anotar la respuesta de cada fila.
3. Confirmar qué documentos de la sección 7 se entregan y cuándo.
4. Cerrar con las fechas de la sección 10.
