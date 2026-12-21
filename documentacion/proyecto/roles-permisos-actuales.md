# Roles y permisos actuales del portal · Matrícula MPAZ

**21-12-2026 (actualizado).** Describe lo que el sistema permite **hoy** con la
matriz cargada en la base (`mpaz_matricula`) y escrita en el repositorio
(`database/modulos/matricula/pasos/`, últimos pasos 38 a 46).
La versión resumida está en el anexo A de la documentación técnica.

## 1. Cómo funciona el permiso

- Cada permiso es un par **área:acción** guardado en `rol_permiso` y entregado
  al iniciar sesión como una credencial `permiso` (`GENERAL:LEER`, …).
- Las pantallas exigen el permiso en el servidor (`[Authorize(Policy="Permiso:AREA:ACCION")]`);
  los bloques sensibles de la ficha y el PDF se recortan además por área, así que
  un permiso de entrada no da acceso al expediente completo.
- Si a un funcionario se le **quitan** permisos, su sesión se invalida en la
  siguiente petición; si se le agregan, debe volver a entrar.
- Cada lectura y cada cambio queda en auditoría (`registros_acceso`,
  `historial_cambios`).

## 2. Qué abre cada permiso

| Pantalla o acción | Permiso que exige |
| --- | --- |
| Listado de alumnos | `GENERAL:LEER` |
| Ficha del alumno (consulta) | `GENERAL:LEER` + el área de cada bloque |
| Bloques de la ficha y copia PDF | `FAMILIA:LEER`, `RETIRO:LEER`, `SALUD:LEER`, `PIE:LEER`, `JUDICIAL:LEER`, `AUTORIZACIONES:LEER`, `DOCUMENTOS:LEER`, `MEDICACION:LEER`, `SITUACION_FAMILIAR:LEER` |
| Asistente de la ficha (ver y guardar pasos) | `GENERAL:LEER`; guardar exige `GENERAL:CREAR` o `GENERAL:EDITAR` |
| Iniciar matrícula, confirmar, registrar firma, anular | `GENERAL:CREAR` |
| Validar matrícula (revisión de Dirección) | `GENERAL:VALIDAR` |
| Validar documentación del expediente | `DOCUMENTOS:VALIDAR` |
| Subir documentos | `DOCUMENTOS:CREAR` |
| Marcar un requisito documental | `DOCUMENTOS:EDITAR` |
| Descargar un documento | `DOCUMENTOS:LEER` |
| Revocar una autorización | `AUTORIZACIONES:EDITAR` |
| **Registrar una nota de retiro** (ficha del alumno) | `RETIRO:EDITAR` o `RETIRO:CREAR` |
| **Ver notas de retiro** | `RETIRO:LEER` |
| **Ver/registrar observaciones de situación familiar** | `SITUACION_FAMILIAR:LEER` / `CREAR` / `EDITAR` |
| **Fichas médicas del personal** (`/personal/fichas-medicas`) | roles `UTP` o `DIRECCION` (por nombre de rol) |
| Registrar una dosis | `MEDICACION:CREAR` (además, `Medicacion:Habilitada=true`) |
| Ver las órdenes médicas (`/ordenes-medicas`) | `MEDICACION:LEER` |
| Cargar una orden médica | `MEDICACION:CREAR` (TENS), desde la ficha en Enfermería |
| Validar una orden médica | `MEDICACION:VALIDAR` (Dirección; no puede ser quien la cargó) |
| Certificado: generar | `DOCUMENTOS:CREAR` o `DOCUMENTOS:EDITAR` (Secretaría) |
| Certificado: ver historial | `DOCUMENTOS:LEER` |
| Certificado: firma impresa | no depende del permiso: firma el funcionario con rol `DIRECCION` vigente, aunque lo genere Secretaría |
| Validación pública de certificado por folio | sin sesión (página pública) |
| Reportes en pantalla | `GENERAL:EXPORTAR` (el código exige exportar para abrir el reporte) |
| Reportes en CSV | `GENERAL:EXPORTAR` o `DOCUMENTOS:EXPORTAR` |
| Reporte de faltantes documentales | `DOCUMENTOS:LEER` |
| Alertas de vencimiento | `AUTORIZACIONES:LEER` y/o `MEDICACION:LEER` (solo Secretaría y Dirección) |
| Certificados (`/Certificados`) | `DOCUMENTOS:LEER` (TENS no entra) |
| Enfermería (`/Enfermeria`, panel TENS) | `MEDICACION:LEER` (solo TENS y UTP) |
| Descarga de la ficha de matrícula, comprobante y versión | `DESCARGAMATRICULA` (Secretaría, Dirección, Inspectoría, UTP, Convivencia) |
| Botón Reportes de estudiantes | `GENERAL:EXPORTAR` o rol Convivencia |
| Reporte de egresados en pantalla y CSV | `EGRESO:LEER` / `EGRESO:EXPORTAR` |
| Cuentas de funcionarios (`/admin/funcionarios`) | `ADMIN:ADMINISTRAR` |
| Actividad y auditoría (`/Home/Actividad`) | `AUDITORIA:LEER` (Secretaría, Dirección, Inspectoría y Administración TI) |
| Año escolar (`/Configuracion`, activar año) | roles `SECRETARIA` o `DIRECCION` (por nombre de rol, no por permiso) |
| Eliminar por completo a un alumno (tarjeta al final de General) | roles `SECRETARIA` o `DIRECCION` (por nombre de rol), con motivo obligatorio; queda en auditoría |
| Inicio (`/`) | solo estar autenticado; cada indicador aparece si la sesión tiene el área |

## 3. Matriz vigente

Leyenda: **L** = leer · **C** = crear · **E** = editar · **V** = validar ·
**X** = exportar · **A** = administrar · **—** = sin acceso.

| Área | SECRETARÍA | DIRECCIÓN | INSPECTORÍA | PIE | UTP | CONVIVENCIA | TENS | DOCENTE | ADMIN_TI |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| General | L C E X | L V X | L E | L | L X | L | L | L | — |
| Familia | L C E | L | L E | L | L | L | L | — | — |
| **Retiro** | **L** | **L** | **L** | — | **L C E** | **L C E** | — | — | — |
| Salud | L C E | L | — | L | L | — | L | — | — |
| PIE | — | L | —* | L | L | — | — | — | — |
| Judicial | L C E | L | — | — | L | — | — | — | — |
| Autorizaciones | L C E | L V | L | — | L | L | — | — | — |
| **Situación familiar** | — | **L** | **L*** | **L*** | **L C E** | **L C E** | — | — | — |
| Documentos | L C E X | L V X | L | L | L X | L | L | — | — |
| Medicación | — | L V | — | — | L | — | L C A | — | — |
| Administración | — | — | — | — | — | — | — | — | L A |
| Auditoría | L | L | L* | — | — | — | — | — | L |
| **Fichas médicas del personal** | — | **Sí** | — | — | **Sí** | — | — | — | — |
| **Egreso de 8º básico** | **L C E X** | **L C E X** | **L C E X** | — | — | — | — | — | — |

El asterisco marca una sección que el portal **oculta** aunque la tabla de
permisos conserve la fila: las reglas por rol viven en
`Seguridad/AccesoSecciones.cs`.

Notas: el área `RETIRO` cubre notas de retiro (orden de alejamiento, retiro
autorizado/no autorizado) y retiro autorizado. La columna *Fichas médicas del
personal* es por nombre de rol (UTP y Dirección), no por permiso de área.

## 4. Qué hace cada rol, en la práctica

| Rol | Puede | No puede |
| --- | --- | --- |
| **Secretaría / matrícula** | Crear alumnos y matrículas, capturar y editar los pasos de la ficha, subir documentos, revocar autorizaciones, confirmar y anular, exportar matrículas y CSV, ver salud, antecedentes judiciales, **notas de retiro (solo lectura)**, la actividad del sistema, **registrar, corregir y anular el egreso de 8º** y **eliminar alumnos con motivo** | Escribir notas de retiro, validar, validar documentación, ver PIE, situación familiar o medicación, administrar cuentas, ver fichas médicas del personal |
| **Dirección** | Ver todo el expediente (salud, PIE, judicial, medicación, situación familiar), validar matrícula/autorizaciones/documentación, exportar, ver fichas médicas del personal, **notas de retiro (solo lectura)**, **registrar, corregir y anular el egreso de 8º** y **eliminar alumnos con motivo** | Crear o editar matrículas y notas de retiro; registrar firma; revocar autorizaciones |
| **Inspectoría** | Ver los datos del estudiante (General, Familia), autorizaciones, documentos, notas de retiro y situación familiar (solo lectura); editar General y Familia; **registrar el egreso de 8º y descargar el CSV de egresados** | Ver PIE, salud, medicación, judicial o la sección Actividad (se le quitaron el 10-12-2026); crear/confirmar matrículas, escribir notas de retiro, validar el resto del expediente, revocar autorizaciones, eliminar alumnos |
| **Equipo PIE** | Ver datos generales, familia, PIE, documentos, **salud** y situación familiar (solo lectura desde el 10-12-2026) | Ver judicial, autorizaciones, retiro o el libro de medicación; cualquier escritura |
| **UTP** | Ver todo el expediente y exportar, **registrar y editar notas de retiro**, **ver/crear/editar observaciones de situación familiar**, ver fichas médicas del personal | Crear/eliminar matrículas, validar institucionalmente, revocar autorizaciones |
| **Convivencia Escolar** | Ver datos generales, familia, retiro, autorizaciones, documentos y situación familiar; **registrar y editar notas de retiro y observaciones de situación familiar** | Ver salud, PIE, judicial o medicación; crear matrículas o revocar autorizaciones |
| **TENS** | Ver datos generales, familia, salud, medicación y documentos del expediente. Con medicación habilitada, registrar dosis y atenciones y corregir el motivo y tratamiento de sus propias atenciones | Entrar a Certificados o Alertas de vencimiento; ver PIE, judicial, autorizaciones o retiro; editar el expediente, validar o exportar; crear/confirmar matrículas |
| **Docente** | Ver solo el listado y los datos mínimos del alumno (identificación, curso, estado) | Ver familia, salud, retiro, PIE, judicial, autorizaciones, documentos, situación familiar o medicación |
| **Administración TI** | Gestionar cuentas de funcionarios, roles y consultar auditoría | Entrar al listado o a la ficha de alumnos; ver datos clínicos |

## 5. Observaciones sobre la matriz actual

1. **Notas de retiro**: escriben **UTP y Convivencia**; **Secretaría,
   Inspectoría y Dirección** solo leen (pasos 17 y 24). `VALIDAR` no aplica al
   área.
2. **Situación familiar** es un área propia (`SITUACION_FAMILIAR`), distinta de
   Salud y Judicial: UTP y Convivencia leen/crean/editan, Dirección lee.
3. **Fichas médicas del personal** viven en el apartado *Personal*, fuera de
   UTP, con acceso por rol a **UTP y Dirección**.
4. **La medicación está habilitada por configuración** (`Medicacion:Habilitada=true`, por orden expresa del 25-11-2026),
   así que TENS ve el panel y puede registrar dosis (con orden VIGENTE validada + autorización otorgada); el protocolo se aprobó el 10-12-2026. TENS carga la orden médica y Dirección la valida; quien la cargó no puede validarla.
5. **Configuración → Año escolar usa nombres de rol**, no permisos.
5b. **Egreso de 8º** tiene área propia (`EGRESO`, paso 34). Secretaría,
   Dirección e Inspectoría registran, corrigen y anulan; los tres descargan el
   CSV de egresados (paso 41, pedido del colegio al cerrar la prueba). El
   egreso se registra en una ventana modal desde la tarjeta «Egreso de 8º
   básico» (ancho completo, inicio de General) y se permite en el año activo
   cuando el alumno termina 8º, o en un año anterior.
5c. **Eliminar alumno** es por nombre de rol (`SECRETARIA` o `DIRECCION`), no
   por permiso de área. Exige motivo y confirmación, borra en una transacción
   todas las filas relacionadas (con los disparadores bloqueantes desactivados
   y reactivados en la misma transacción) y deja una fila en auditoría con el
   motivo.
6. **Administración TI no puede ver alumnos**, por diseño.
7. Matriz aprobada como base, pero evolutiva: seguirá ajustándose por implementaciones aún no aplicadas del todo. En la base del **colegio** aún no está cargada: queda pendiente según `documentacion/proyecto/decisiones-pendientes-colegio.md`.
8. **Confirmado por el colegio el 26-11-2026:** la matrícula la crea y formaliza
   **Secretaría**; sobre el área `General` la matriz vigente ya coincide con lo
   confirmado (Secretaría L C E X · Dirección L V X · Inspectoría L E · PIE L ·
   UTP L X · Convivencia L · TENS L · Docente L), sin cambios de código. La
   autorización de paracetamol se responde en la ficha de matrícula.
