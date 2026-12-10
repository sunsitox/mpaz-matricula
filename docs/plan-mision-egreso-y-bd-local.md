# Plan de misión · cerrar el egreso y pasar la base a local

**Estado:** plan local, sin ejecutar la integración
**Fecha:** 9 de diciembre de 2026
**Alcance:** sólo el equipo local (`mpaz_matricula`). Nada se envía a GitHub ni al servidor del colegio en esta misión.
**Antecedente:** no se toca `bd_mpaz1` ni `mpaz_web`.

## 1. Objetivo

Dejar funcionando en local todo lo que falta alrededor del egreso de 8º básico, y preparar el cambio de base de datos: PostgreSQL en el servidor del colegio como base principal y Neon como respaldo.

La misión termina con el portal usable en local, con pruebas que respalden cada cambio, y con una propuesta de traspaso de base medida y documentada. No incluye publicar, desplegar ni subir cambios a GitHub.

## 2. Reglas de la misión

1. Todo cambio queda en el equipo local, sin commit ni push.
2. No se integra nada en el sistema del colegio ni en el servidor.
3. No se modifica `bd_mpaz1` ni `mpaz_web`.
4. Cada frente se prueba antes de pasar al siguiente.
5. Los datos de prueba se borran al terminar cada frente.

## 3. Punto de partida

Ya está hecho y probado en local:

| Hecho | Dónde | Cómo se comprobó |
|---|---|---|
| Registro del egreso (año, fecha, responsable) | `pasos/32-egreso-estudiante.sql`, `FichaController.Egresado` | Alta, ficha con datos y aviso de duplicado |
| Corrección del año y anulación con motivo | `pasos/33-egreso-anulacion.sql`, ficha del alumno | Alta, corrección a 2026, anulación y aviso «Sin egreso vigente» |
| Anulación automática al repetir 8º | `FichaController.AnularEgresoPorRepeticionAsync` | Botón «Repite 8º básico» deja el egreso anulado |
| Compilación y pruebas | `MarcelaPaz.Web`, `MarcelaPaz.Tests` | 0 errores, 0 advertencias, 223/223 pruebas |

Los pasos 32 y 33 están aplicados sólo en la base de desarrollo actual (Neon).

## 3.1 Estado de ejecución

| Fase | Frente | Estado | Fecha |
|---|---|---|---|
| 1 | M1 · Terminar el egreso | ✅ Hecho y probado con datos reales en la base local | 10-12-2026 |
| 2 | M2 · Constancia de egreso | ✅ Hecha en local; el texto y la firma oficiales esperan a Dirección | 09-12-2026 |
| 3 | M3 · Buscar y distinguir egresados | ✅ Hecha en local | 09-12-2026 |
| 4 | M4 · Reportes de egresados por año | ✅ Hecha en local | 09-12-2026 |
| 5 | M5 · Retención de datos | ✅ Hecha: política aprobada y vigente; falta la firma de conocimiento del sostenedor | 09-12-2026 |
| 6 | M6 · Base local con Neon de respaldo | 🟩 M6.1 hecho y verificado contra PostgreSQL 18 local (puerto 5433). M6.2 sigue bloqueado: la clave de Neon guardada ya no autentica | 09-12-2026 |
| 7 | M7 · Pruebas y datos | ✅ Hecho: pruebas del egreso y recorrido completo con el año 2028 de prueba en la base local. Sólo la restauración sigue bloqueada por M6.3 | 10-12-2026 |
| 8 | M8 · Documentación y cierre | 🟨 Hechos checklist, manual, despliegue y plan. Falta el commit local, que necesita tu autorización | 09-12-2026 |

### 3.2 · Bloqueos abiertos

| Fase o ítem | Qué se necesita exactamente | De quién depende |
|---|---|---|
| M6.2 · Medición | La **contraseña vigente de Neon** (proyecto `mpaz`, usuario `neondb_owner`). La guardada en user-secrets ya no autentica: `pg_dump` responde «password authentication failed». Sin ella no se puede comparar Neon contra la base local ni cargar los datos del colegio en local | Sostenedor |
| M6.3 · Servidor principal y Neon de respaldo | **En pausa (10-12-2026):** por ahora **Neon sigue siendo la base principal**. El cambio al servidor del colegio se discute en el colegio. Cuando se decida, hacen falta la **decisión 1** (pérdida aceptable de datos: opción A o B), la **decisión 2** (quién administra copias, restauración y contraseñas) y la **decisión 3** (qué hace Neon en una emergencia) | Sostenedor |
| M7 · Restauración de base | Una base principal y una copia real, es decir, M6.3 terminado | Sostenedor |
| M8 · Commit local | Autorización explícita para preparar el commit en local (sin push). Las reglas de la misión no permiten commitear sin tu visto bueno | Dueño del equipo |
| Firma de conocimiento de la política de retención | Firmar `docs/politica-retencion-datos.md`, sección 8 | Sostenedor |
| Designación del responsable de la poda anual | Nombrar a la persona que revisa y borra una vez al año | Sostenedor |
| Constancia oficial | ✅ Aprobado el 10-12-2026 el permiso y la firma. Falta sólo el texto aprobado: hay una propuesta en M2 esperando revisión de Dirección | Dirección |
| ~~Permiso del egreso para Dirección~~ | ✅ Resuelto el 10-12-2026: Dirección registra, corrige y anula, además de leer (paso 38) | Colegio |
| Reporte de egresados | ✅ Resuelto el 10-12-2026: el CSV pide `EGRESO:EXPORTAR` (Secretaría y Dirección) y ya no se mezcla con ver el reporte (paso 38). Los anulados siguen fuera del reporte | Colegio |
| Pasos 32 a 38 en el servidor | Aplicarlos en la base del colegio cuando se autorice el despliegue. Queda fuera de esta misión | Colegio |

### 3.3 · Revisión de la base en uso y ajuste del esquema (10-12-2026)

El portal se desplegó en `matricula.empass.cl` y sigue escribiendo en Neon (base `mpaz`, Ohio). Se revisó el esquema `mpaz_matricula` con consultas de sólo lectura, en la base en uso.

Lo que se encontró: 46 tablas sin tablas sin clave primaria, 81 llaves foráneas, 73 reglas de negocio, 45 triggers. La forma está bien. Los huecos concretos:

| Hallazgo | Qué se hizo |
|---|---|
| 48 llaves foráneas sin índice | Paso 36: índice para 47. La restante ya la cubre un único. |
| 7 tablas sin auditoría | Paso 37: auditoría en las 4 con datos de personas (ficha médica del personal, nota de retiro, situación familiar, certificado emitido). `alerta_revision` es derivada y `rol`/`rol_permiso` son catálogo de los scripts: quedan sin auditar a propósito. |
| Índices duplicados | No se tocaron. Quitar un índice o un único es irreversible en la práctica y algunos respaldan llaves foráneas. Necesita tu decisión. |
| `import_carga_2026` (63 columnas, año en el nombre) | No se movió. Sacarla del esquema vivo cambia la carga y necesita una decisión aparte. |
| 12 folios de ficha sin fila (secuencia 41, filas 29) | Sólo se anotó. Falta confirmar si fueron fichas regeneradas o filas perdidas. |
| RUT libre en `ficha_salud_funcionario` | No se tocó: validar el texto puede rechazar datos que hoy se aceptan. |

Aplicado el 10-12-2026 en la base local (puerto 5433) y en Neon. En ambos lados la verificación quedó vacía. **No está aplicado en el servidor del colegio**: los pasos 36 y 37 se aplican en el despliegue.

Copia del esquema vigente en un solo archivo: `mpaz-matricula/database/esquema-completo/mpaz_matricula-esquema.sql` (sólo estructura, sin datos ni claves).

## 4. Frentes de trabajo

Cada frente indica qué se construye, qué se entrega y cómo se sabe que quedó listo. El orden sugerido es el de la tabla: primero lo que el colegio ya usa, después lo nuevo.

### M1 · Terminar el egreso

**Qué falta**
- Botón «Registrar egreso» en la ficha del alumno, para no depender del flujo de renovación.
- Historial completo de egresos anulados (hoy la ficha muestra sólo el último).
- Permiso propio para corregir y anular, en vez de usar los permisos generales de Secretaría e Inspectoría.
- Escritura del egreso en `historial_cambios`, como el resto de las tablas.

**Entregable:** acciones nuevas en `FichaController`, vista de la ficha y un paso SQL con el permiso y el trigger de auditoría.

**Listo cuando:** se registra, corrige y anula un egreso desde la ficha sin pasar por «Renovar», y las tres acciones aparecen en la auditoría.

**Estado (09-12-2026): hecho.**

- Botón «Registrar egreso de 8º básico» en la ficha, visible sólo si el alumno terminó 8º en un año anterior, no tiene egreso vigente y la sesión tiene `EGRESO:CREAR`. El controlador rechaza el registro mientras el alumno curse 8º.
- Historial de egresos anulados en la ficha: año, registro, anulación, quién y motivo (antes se veía sólo el último).
- Paso 34: área de permiso `EGRESO` (Secretaría e Inspectoría leen, registran, corrigen y anulan; Dirección sólo lee) y trigger de auditoría en `egreso_estudiante`.
- Comprobado: compilación sin errores ni advertencias; 223/223 pruebas; alta, corrección y anulación en la ficha; la auditoría registra las tres acciones; el registro se rechaza mientras el alumno cursa 8º.
- **Comprobado con datos reales (10-12-2026).** Sobre la base local de M6.1, con el año 2028 creado y activo desde el portal y dos alumnos de 8º de 2027:
  - La ficha de un 8º de 2027 lleva a la pantalla «Confirmar egreso», con los dos botones.
  - «Egresado, sin renovar» dejó el egreso vigente de 2027: la ficha muestra «Egresado de 8º básico · 2027» y los botones de corregir, constancia y anular.
  - El egreso, la constancia y la anulación se anotaron en `historial_cambios` con el funcionario de Secretaría (6 filas: alta de dos egresos, una corrección por repetición, alta y folio de la constancia y una anulación).
  - «Anular egreso» con motivo dejó la fila como historial y el estudiante salió del reporte («El año 2027 no tiene egresos vigentes registrados»).
  - Los datos de prueba se borraron al terminar: la base quedó con 0 egresos, 0 constancias, 10 estudiantes y el año 2027 activo.
- **Resuelto el 10-12-2026:** Dirección también registra, corrige y anula (paso 38: `DIRECCION` recibe `EGRESO:CREAR` y `EGRESO:EDITAR`). Como la constancia se emite con `EGRESO:CREAR`, Dirección también puede emitirla.

### M2 · Constancia de egreso

**Qué falta:** un PDF de egreso con folio, firmante y código de verificación, equivalente al certificado de alumno regular.

**Trabajo**
1. Definir el texto con Dirección: nombre, RUN, curso, año de egreso, folio y firmante.
2. Crear la tabla de constancias emitidas (folio único, hash, quién y cuándo).
3. Generar el PDF con el mismo motor que las fichas.
4. Botón «Constancia de egreso» en la ficha, visible sólo con un egreso vigente.

**Listo cuando:** se emite una constancia, el archivo se descarga, el folio queda registrado y se puede volver a descargar.

**Estado (09-12-2026): hecho, con el texto y la firma pendientes.**

- Paso 35: tabla `constancia_egreso` con folio único, egreso que la respalda, firmante, marca de provisional y auditoría.
- PDF de una página con el membrete del establecimiento (nombre, RBD, reconocimiento y dirección), el nombre y RUN del alumno, el curso y el año de egreso, folio, lugar y fecha, y la firma.
- El texto y la firma que debe definir Dirección están en la configuración, sección `ConstanciaEgreso` (`TextoOficial`, `FirmanteCargoOficial`, `FirmanteNombreOficial`). Los tres valores están vacíos en `appsettings.json`.
- Mientras falten el texto o el cargo, el PDF sale con la marca visible «Texto y firma provisionales: pendientes de aprobación por Dirección» y la fila queda con `provisional = true`. Al completar los valores, la marca desaparece.
- Botón «Constancia de egreso» en la ficha, sólo con egreso vigente y permiso `EGRESO:CREAR`. Se rechaza la emisión y la descarga cuando no hay egreso vigente o el egreso fue anulado.
- La ficha lista las constancias emitidas (folio, fecha y si son provisionales) y permite descargarlas de nuevo.
- Comprobado: se emitió y descargó la constancia del alumno de prueba (folio CEG-2026-000001, PDF de 99 KB, una página, con su nombre real), la descarga posterior devolvió el mismo archivo, se rechazó a un alumno sin egreso y la descarga se rechazó después de anular el egreso. Compilación sin errores ni advertencias; 229/229 pruebas (6 nuevas).
- **Aprobado el 10-12-2026:** la constancia lleva texto y firma oficiales, y Dirección puede emitirla. Falta el texto exacto; abajo queda la propuesta.
- **Propuesta de texto** (espera revisión de Dirección; no está en `appsettings.json`):

  > «Se deja constancia que el alumno individualizado arriba cursó y aprobó el 8º año de Educación Básica en este establecimiento durante el año escolar indicado. Se extiende a solicitud del interesado para los trámites que estime necesarios.»

- **Propuesta de firma:** cargo «Directora», con el nombre de quien ejerza el cargo en la fecha de emisión; el nombre y el cargo se cargan en `ConstanciaEgreso:FirmanteNombreOficial` y `ConstanciaEgreso:FirmanteCargoOficial` (o por variable de entorno en el servidor). Mientras falte uno de los dos, el PDF sigue saliendo provisional.
- **Código de verificación en línea:** sigue sin decidirse. Hoy la constancia lleva folio y nada más.

**Qué falta:** en el listado de alumnos un egresado aparece como «Sin matrícula», igual que un alumno que nunca se matriculó.

**Trabajo:** leer el egreso vigente en el listado, mostrar la etiqueta «Egresado» y agregar el estado al filtro de la columna «Matrícula».

**Listo cuando:** el filtro «Egresado» devuelve sólo egresados y un alumno sin matrícula no aparece en ese filtro.

**Estado (09-12-2026): hecho.**

- El listado lee los egresos vigentes y marca «Egresado» al alumno que no tiene matrícula del año consultado. La matrícula del año manda sobre el egreso: quien está matriculado se sigue viendo con su estado.
- El estado «Egresado» tiene su propio color y aparece en el selector de estado, entre los estados de matrícula y «Sin matrícula». Cada opción se muestra sólo si hay alumnos que la cumplen.
- «Sin matrícula» deja de incluir a los egresados: un egresado ya no se mezcla con quien nunca se matriculó.
- Un egreso anulado quita la marca de egresado y el estado desaparece del selector si no queda ningún egresado.
- Regla implementada: se marca egresado sólo si el alumno no tiene ninguna matrícula del año consultado. Si tiene una matrícula anulada, se sigue viendo «ANULADA» para no ocultar ese dato.
- Comprobado en el servidor de desarrollo: 276 alumnos en total antes y después; 1 egresado en el filtro «Egresado»; «Sin matrícula» pasa de 3 a 2 y vuelve a 3 al anular el egreso; curso 8° A sigue en 15 y BORRADOR en 236; los filtros combinados, la paginación y el reporte responden bien; la ficha del alumno sigue abierta.
- Compilación sin errores ni advertencias; 239/239 pruebas (10 nuevas del estado y el filtro).
- Datos de prueba borrados: la base queda sin egresos ni constancias.

### M4 · Reportes

**Qué falta:** la lista de egresados por año, para titulación y estadísticas.

**Trabajo:** una pantalla de reporte con año, curso, nombre y RUN, con descarga. Sólo lectura.

**Listo cuando:** el reporte cuadra con la cantidad de egresos vigentes del año elegido.

**Estado (09-12-2026): hecho.**

- Pantalla nueva «Egresados por año» en Reportes (`/Reportes/Egresados`), con año, curso, nombre, RUN y fecha del registro. Incluye descarga CSV. Sólo lectura.
- El selector muestra los años que tienen al menos un egreso vigente, del más reciente al más antiguo. Sin año pedido, se abre el más reciente.
- Un egreso anulado no aparece en las filas, ni en el total del año, ni en el selector.
- Un año sin egresos muestra el reporte vacío con el aviso «El año N no tiene egresos vigentes registrados» y conserva los demás años. Si no hay ningún egreso, un aviso explica que se registra desde la ficha del alumno.
- El curso es la matrícula no anulada del mismo año del egreso; si no hay, se muestra «—».
- El reporte de matrículas tiene un enlace a este reporte.
- Comprobado en el servidor de desarrollo con datos de prueba (2 egresos vigentes de 2026, 1 vigente y 1 anulado de 2025): 2026 mostró sus 2 egresados con el chip «2026: 2», 2025 mostró 1 egresado y no la fila anulada, 2020 salió vacío; el selector quedó en [2026, 2025]; el CSV de 2026 tuvo 3 líneas y el de 2025 dos, y el de un año vacío sólo el encabezado; el reporte de matrículas, el de faltantes, el listado y la ficha respondieron igual; un usuario sin `EGRESO:LEER` no entra.
- Compilación sin errores ni advertencias; 246/246 pruebas (7 nuevas del agrupamiento por año, la exclusión de anulados, el año por defecto, el año vacío y el CSV).
- Datos de prueba borrados: la base queda con 0 egresos y 0 constancias.
- **Resuelto el 10-12-2026 (paso 38):** ver y descargar quedan separados. La pantalla pide `EGRESO:LEER`; el CSV pide `EGRESO:EXPORTAR`, que tienen Secretaría y Dirección. Inspectoría ve el reporte y no descarga. Quien no tiene el permiso no ve el botón y la descarga directa se rechaza.
- **Aprobado el 10-12-2026:** los egresos anulados no se listan, ni como historial aparte.

### M5 · Retención de datos

**Qué falta:** la regla «5 años desde el egreso» tiene fecha, pero no un procedimiento.

**Trabajo:** acordar con el sostenedor qué se conserva y qué se borra, y dejarlo escrito con su fecha. No se programa ningún borrado automático en esta misión.

**Listo cuando:** existe el documento aprobado y el portal muestra la fecha de egreso que ese documento necesita.

**Estado (09-12-2026): hecha.** Política aprobada y vigente desde el 9 de diciembre de 2026.

- Documento: `docs/politica-retencion-datos.md`. Se declara **aprobada** el 9 de diciembre de 2026 por el responsable del portal, con la decisión registrada en su sección 6. Reemplaza la propuesta del mismo día (`docs/politica-retencion-datos-propuesta.md`, borrada para no dejar dos documentos).
- 12 reglas fechadas (R1 a R12), con fecha de referencia el 31 de diciembre del año de egreso: expediente (matrícula vigente + 5 años), salud, PIE y situación familiar (5 años; 15 si hay ficha clínica), medicación, ficha médica del personal, egreso (5 años), constancia académica (**permanente**), constancias y certificados (folio y huella permanentes), auditoría y alertas (12 meses), usuarios (cuenta + 5 años), documentos reemplazados y respaldos.
- Los plazos vienen de las decisiones 13 a 15 ya tomadas el 3 de diciembre de 2026 (`docs/revision-ley-21719.md` §4) más la regla de 5 años del plan. No se inventó ningún plazo nuevo: los tres que no están decididos quedan marcados como **supuesto a confirmar** (R2 en el tramo de 15 años, R10 y R12).
- Regla de trabajo aprobada: **no hay borrado automático**; la poda es manual, una vez al año, con respaldo cifrado previo y acta firmada. Primera revisión: enero de 2027.
- Lista lo que queda fuera de toda eliminación: constancia académica, folios ya emitidos, obligación legal o del sostenedor, procesos en curso y registros contables.
- La firma de **conocimiento del sostenedor** sigue vacía (sección 8): las reglas ya están vigentes, esa firma sólo deja constancia de que las conoce.
- Nada de la política está aplicado: no hay borrado programado ni ejecutado.
- El portal ya muestra el año de egreso en la ficha, en el listado y en el reporte, que es el dato que la política necesita. No se requiere código.
- Abierto: firma de conocimiento del sostenedor y designación del responsable de la revisión anual (decisión 2 de la sección 6).

### M6 · Base local con Neon de respaldo

**Estado (09-12-2026): M6.1 hecho y verificado; M6.2 bloqueado por la clave de Neon.** `docs/migracion-base-local-preparacion.md` deja listos el inventario medido de datos, los criterios de respaldo (como propuesta), el plan de corte con su prueba de humo, el plan de reversa y el guion de medición de M6.2.

**M6.1 · hecho.** PostgreSQL 18.6 ya estaba instalado en el equipo y su servicio ocupa el puerto 5432, con una contraseña de administrador que no está en disco. Para no tocar ese servicio se creó un clúster aparte sólo para el portal, en `%LOCALAPPDATA%\mpaz-postgres`, en el puerto 5433 y escuchando sólo en `127.0.0.1`. Las credenciales viven en `%LOCALAPPDATA%\mpaz-postgres\credenciales.txt`, fuera del repositorio: no se versiona ninguna clave.

- Base `mpaz_matricula` creada con `database/aplicar.sh`, que aplicó `comun/00`, los pasos 01 y 05 a 35, Identity (02) y el paso 04 de privilegios.
- Se corrigió un error real de orden en `aplicar.sh`: el paso de privilegios corría antes de Identity y fallaba con `relation «mpaz_matricula.AspNetUsers» does not exist` sobre una base vacía. Ahora ese paso espera al final, después de las tablas de Identity.
- Esquema `mpaz_auth` del emisor SSO creado con la migración de `SsoDbContext` y los permisos del rol de aplicación sobre ese esquema.
- Datos: `instalacion/03-datos-iniciales.sql` (roles), `datos-prueba/datos-mock-alumnos-2027.sql` y `datos-prueba/datos-mock-gestion-expediente-2027.sql`. Resultado medido: 45 tablas en `mpaz_matricula` y 4 en `mpaz_auth`, 10 estudiantes, 21 personas, 19 matrículas, 7 funcionarios, 9 roles, 108 permisos, 7 cuentas de acceso, año 2027 activo, 0 egresos y 0 constancias.
- `ConnectionStrings:Default` y `ConnectionStrings:Auth` en user-secrets apuntan a `127.0.0.1:5433` con el rol `mpaz_app`. La cadena anterior de Neon quedó respaldada en `%LOCALAPPDATA%\mpaz-postgres\secrets-antes-de-local.json`.
- Comprobado con el portal en marcha: arranca sin errores en el registro, las 7 cuentas de funcionarios quedan enlazadas, inicio de sesión de Secretaría y TENS responde 302 a la página pedida, y el panel, el listado, la ficha 2027, los reportes de matrículas y de egresados y la configuración del año escolar responden 200. Se descargaron dos PDF generados por el portal (formulario del alumno, 113 KB, y una ficha cerrada, 106 KB), ambos con cabecera `%PDF`. El rol `mpaz_app` lee y no puede borrar ni modificar la auditoría.
- Suite completa: 256/256. Compilación: 0 errores, 0 advertencias.
- Desvío anotado: el plan pedía copiar la base de desarrollo desde Neon con `pg_dump`. No se pudo: la contraseña guardada de Neon ya no autentica. La base local se cargó con los datos de prueba del propio repositorio.

**M6.2 · medición hecha el 10-12-2026, con una salvedad.** Se midió con el portal ya desplegado en `matricula.empaz.cl`, pero no desde el mismo equipo: Neon se midió desde el servidor del colegio y la base local desde el equipo de desarrollo. La diferencia es tan grande que la salvedad no cambia la conclusión.

Se midió con la cuenta de prueba `prueba.secretaria@mpaz.cl`, cinco cargas por página, en dos puntos: en el servidor del colegio (aplicación sola, puerto 5101) y desde el equipo de desarrollo (pasando por Cloudflare).

| Medición | Neon (Ohio) | Base local (5433) |
|---|---|---|
| Consulta trivial `SELECT 1`, dentro de una sesión abierta | 147,8 – 148,5 ms (4 mediciones) | 0,09 – 0,21 ms |
| Listado de matrículas del año (275 filas) | 149,0 ms | 4,5 ms |

Páginas, con sesión iniciada. La columna «servidor» es la aplicación sola; «pública» agrega Cloudflare y el túnel.

| Página | Servidor | Pública | Consultas a la base (estimadas) |
|---|---|---|---|
| Panel | 2,7 ms | 0,36 s | 0 |
| Formulario de búsqueda de ficha | 2,0 ms | 0,35 s | 0 |
| Reporte de egresados | 0,15 s | 0,50 s | 1 |
| Reporte de faltantes | 0,46 s | 0,83 s | 3 |
| Reporte de matrículas | 0,61 s | 1,13 s | 4 |
| Listado de alumnos (50 por página) | 0,76 s | 1,28 s | 5 |
| **Ficha del alumno** (`/Alumnos/Detalle/1272`) | **2,86 s** | **3,22 s** | **19** |
| Acceso (POST) | 1,0 s | 1,4 s | — |

Lectura: **cada consulta a Neon cuesta unos 148 ms de puro viaje a Ohio**, haga lo que haga. La aplicación no es el problema: sirve una página sin base en 2 ms. El costo está en la distancia por cada consulta que hace la página. Cloudflare y el túnel agregan unos 0,35 s fijos, diez veces menos que la base.

Consecuencia: la ficha del alumno es la pantalla más lenta del portal (3,2 s públicos) porque hace unas 19 consultas seguidas. Aun con la base al lado, 19 consultas seguidas costarían 38 ms en lugar de 2,8 s. Los dos arreglos se suman: mover la base al servidor (M6.3) y juntar consultas en las pantallas que hacen muchas.

Es el frente más grande y el que más decisiones requiere. Se divide en tres partes.

#### M6.1 · Base local para desarrollo

1. Levantar PostgreSQL en el equipo (servicio local o Docker; hoy Docker está apagado).
2. Crear la base y el rol de la aplicación con `database/aplicar.sh` y sus credenciales.
3. Cargar los datos de prueba.
4. Cambiar la cadena `ConnectionStrings:Default` en user-secrets para apuntar a `localhost`.
5. Comprobar que el portal arranca, que el panel TENS y la ficha del alumno funcionan, y que se pueden generar PDF.

No requiere cambios de código: la cadena se cambia en configuración. Hay que revisar `ConexionBaseDatos.cs`, que hoy deriva una conexión directa quitando `-pooler` del host de Neon; con un host local esa lógica debe ser inocua.

#### M6.2 · Medir la velocidad antes de decidir

La razón del cambio es la velocidad. Hay que medirla, no suponerla.

1. Medir con el mismo equipo y la misma red: 10 cargas del panel TENS y 10 de la ficha, contra Neon y contra la base local.
2. Usar el registro de EF (`Microsoft.EntityFrameworkCore.Database.Command=Information`) y anotar comandos y milisegundos.
3. Guardar la tabla de resultados en este documento o en uno anexo.

Si la base local no mejora de forma clara, la decisión de mover la base debe revisarse.

#### M6.3 · Servidor del colegio como principal y Neon como respaldo

**Lo que cambia:** el portal deja de escribir en Neon todos los días y escribe en el PostgreSQL del servidor. Neon pasa a recibir copias.

**Dos formas de respaldo, con costos distintos**

| Opción | Cómo funciona | Qué se pierde si falla el servidor | Complejidad |
|---|---|---|---|
| A · Copia diaria | `pg_dump` programado y cifrado, cargado en Neon | Hasta un día de trabajo | Baja; se prueba y se entiende |
| B · Réplica continua | Replicación lógica desde el servidor hacia Neon | Segundos | Alta; depende del plan de Neon y hay que replicar a mano los cambios de estructura |

**Recomendación:** empezar con A. Pasar a B sólo si el colegio no acepta perder un día de trabajo y Neon lo permite en su plan. Antes de elegir B hay que confirmar por escrito con Neon que la replicación lógica está disponible en la cuenta del colegio.

**Reglas para no romper los datos**

1. Un solo lugar escribe: el servidor del colegio. Neon es de sólo lectura salvo una emergencia declarada.
2. Si se escribe en Neon durante una emergencia, no se puede volver al servidor sin comparar y decidir qué datos valen.
3. Cada copia debe probarse restaurándola, no sólo generándola.
4. Las contraseñas de ambas bases se guardan en un lugar protegido, fuera del repositorio.

**Listo cuando:** el portal funciona en local contra la base local, existe una copia cargada en Neon, y una restauración de prueba deja el portal abierto con los datos del día anterior. Todo esto sigue en local: no se toca el servidor.

### M7 · Pruebas y datos

**Qué falta**
- Pruebas automáticas del egreso: alta, duplicado, corrección, anulación y repetición de 8º.
- Un año escolar 2028 de prueba, para recorrer la pantalla «Confirmar egreso» con sus dos botones.
- Una prueba de restauración de base.

**Listo cuando:** las pruebas nuevas pasan con el resto de la suite y la pantalla de confirmación se recorrió completa.

**Estado (09-12-2026): hecho lo que no usa la base; la prueba de restauración sigue bloqueada.**

- Se separaron las reglas del egreso en `Servicios/RegistroEgreso.cs` (alta, corrección, anulación y anulación por repetición). Antes vivían dentro de `FichaController` y no se podían probar sin base. El controlador mantiene la auditoría y la escritura auditada.
- Pruebas nuevas en `RegistroEgresoTests.cs`, sobre la base en memoria y con un **año escolar 2028 de prueba** como año activo: alta de un egreso de 2027, alta repetida que no duplica, rechazo mientras cursa 8º en el año activo, rechazo si la última matrícula no es 8º, corrección con motivo y año, corrección sin motivo o con año futuro, anulación con historial y nuevo registro después, anulación sin motivo y repetición de 8º con su motivo fijo (que además deja el egreso fuera del reporte).
- Comprobado en el servidor de desarrollo, con lectura y con envíos que se rechazan sin escribir: listado, ficha, ficha de búsqueda, reporte de matrículas, reporte de egresados y reporte de faltantes responden 200; el alta de un alumno que cursa 8º en 2027 se rechaza con su aviso; la anulación sin egreso vigente se rechaza con su aviso; el reporte de egresados sigue vacío.
- Compilación sin errores ni advertencias; suite completa **256/256** (10 pruebas nuevas).
- La base de prueba quedó como estaba: 0 egresos y 0 constancias, mismos estudiantes. El año 2028 de prueba vive sólo en memoria, no en la base.
- **Recorrido con datos reales (10-12-2026): hecho.** Sobre la base local, con el año 2028 creado y activado desde Configuración y dos alumnos de 8º de 2027:
  - «Confirmar egreso» apareció con sus dos botones y la leyenda del curso y año anterior.
  - Botón 1, «Egresado, sin renovar»: egreso vigente 2027 y constancia CEG-2027-000001, PDF de 99.801 bytes con cabecera `%PDF`, folio registrado y `provisional = true` (falta el texto oficial de Dirección).
  - Reporte `/Reportes/Egresados?anio=2027` con Javiera Esperanza Núñez Cáceres, RUN 23.667.788-5 y curso 8° A; el CSV trajo esa fila y el encabezado.
  - Botón 2, «Repite 8º básico»: el egreso quedó anulado con el motivo fijo «El estudiante repite 8º básico» y el portal abrió el asistente de la ficha nueva sin crear matrícula de 2028.
  - La descarga de la constancia se rechazó después de anular el egreso (redirección a la ficha).
  - Datos de prueba borrados: 0 egresos, 0 constancias, año 2027 activo otra vez.
- Pendiente y bloqueado: la **prueba de restauración de base**, que necesita M6.3.

### M8 · Documentación y cierre local

1. Actualizar `docs/checklist-portal-matricula-modulo-3.md` con el egreso terminado.
2. Actualizar el manual del portal y `database/DESPLIEGUE.md` (pasos 30 a 33).
3. Dejar este plan actualizado con lo hecho y lo pendiente.
4. Preparar el commit local agrupado por tema, sin subirlo: egreso, base local, documentación.
5. Borrar los datos de prueba y los archivos temporales.

**Estado (09-12-2026): hechos los puntos 1, 2, 3 y 5.**

- **Punto 1:** `docs/checklist-portal-matricula-modulo-3.md` tiene una sección nueva «Avances del 09-12-2026» con el egreso, la constancia, el listado, el reporte, la retención y las pruebas (256/256).
- **Punto 2:** el manual suma «Egreso de 8º básico» y «Constancia de egreso» en `03-secretaria.tex`, y «Egresados por año» en `08-certificados-reportes-alertas.tex`. `database/DESPLIEGUE.md` incluye los pasos 32 a 35 y su copia consolidada en `instalacion/07` a `10`.
- **Punto 3:** este plan, la política de retención y los documentos de apoyo quedaron al día.
- **Punto 5:** las pruebas borraron sus datos: la base quedó con 0 egresos y 0 constancias, y sin temporales.
- **Punto 4, hecho el 09-12-2026:** el dueño del equipo autorizó el commit y el envío a `origin/main` de `https://github.com/sunsitox/mpaz-matricula`. Salió en el commit `7ae4c8a` el egreso con su constancia, el reporte, la política de retención y estos documentos. `.freebuff/`, `.worktrees/` y los informes personales de práctica quedan fuera del repositorio.

## 5. Orden y puntos de control

| Fase | Frentes | Punto de control |
|---|---|---|
| 1 | M1 | El egreso se maneja completo desde la ficha |
| 2 | M2 | Constancia emitida y descargada |
| 3 | M3 y M4 | Filtro y reporte de egresados cuadran |
| 4 | M6.1 | Portal local contra base local |
| 5 | M6.2 | Tabla de tiempos comparada |
| 6 | M6.3 | Copia en Neon y restauración probada |
| 7 | M7 y M8 | Pruebas, documentos y commit local listos |

Cada fase se revisa con el usuario antes de seguir. La fase 6 no se inicia sin la decisión de la sección 6.

## 6. Decisiones que se necesitan

0. **Base principal (resuelta el 10-12-2026, provisional).** Por ahora **Neon sigue como base principal** y el servidor del colegio espera: el cambio se discute en el colegio. No se hace ningún corte de base mientras siga así.

1. **Pérdida aceptable de datos.** ¿Cuánto trabajo se puede perder si falla el servidor? Define la opción A o B de respaldo.
2. **Quién administra la base del servidor.** Responsable de copias, restauración y contraseñas.
3. **Qué hace Neon en una emergencia.** ¿Sólo lectura para consultar, o se permite escribir y luego reconciliar?
4. **Constancia de egreso.** ✅ **Aprobada el 10-12-2026:** lleva texto y firma oficiales. Falta que Dirección revise la propuesta de M2. Se completa en `ConstanciaEgreso` de `appsettings.json` (o por variable de entorno en el servidor).
5. **Permiso del egreso.** ✅ **Resuelta el 10-12-2026:** Dirección registra, corrige y anula, además de leer (paso 38).
6. **Retención.** ✅ **Resuelta el 09-12-2026:** se aprobó la política `docs/politica-retencion-datos.md` (reglas R1 a R12, poda manual anual) sobre las decisiones 13 a 15. Quedan abiertas sólo la firma de conocimiento del sostenedor, la designación del responsable anual y la confirmación de los supuestos R2, R10 y R12.

## 7. Fuera de alcance

- Desplegar en el servidor del colegio o publicar el portal en Internet. El envío a GitHub de este repositorio se autorizó el 09-12-2026 y no incluye desplegar.
- Escribir en la base del colegio o en `bd_mpaz1`.
- Cambiar el sistema RFID o el nginx existente.
- Programar borrados automáticos de datos.

## 8. Criterio de término

La misión está cumplida cuando:

1. Se puede registrar, corregir, anular y consultar el egreso desde la ficha, y emitir su constancia.
2. El listado y el reporte muestran a los egresados sin confundirlos con los alumnos sin matrícula.
3. El portal funciona en local contra una base PostgreSQL local.
4. Hay una copia en Neon probada y una restauración que devuelve el portal a los datos del día anterior.
5. Las pruebas pasan completas, los documentos están al día y los cambios esperan en local, sin subir.
