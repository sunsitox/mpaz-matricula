# Preparación del paso a la base local con Neon de respaldo (M6)

**Estado:** preparación lista para ejecutar. **Nada se ha instalado ni ejecutado.**
**Fecha:** 9 de diciembre de 2026.
**Base:** fase M6 del plan `docs/plan-mision-egreso-y-bd-local.md`.
**Qué falta para empezar:** la autorización de instalar PostgreSQL en el equipo y las decisiones 1 a 3 de respaldo del plan (pérdida aceptable, quién administra la base, qué hace Neon en una emergencia). Sin ellas este documento no se ejecuta.

Este documento no instala, no cambia configuraciones y no escribe en la base. Deja listos el inventario, los criterios, el plan de corte, el plan de reversa y el guion de medición de M6.2.

---

## 1. Inventario de datos a migrar

Medido en la base de desarrollo el 9 de diciembre de 2026. Base `mpaz`, esquema `mpaz_matricula`; tamaño total **21 MB**. Filas contadas con `count(*)`:

| Grupo | Tabla | Filas |
|---|---|---|
| Estudiantes | `estudiante` | 276 |
| | `persona` | 390 |
| | `estudiante_persona` | 476 |
| Matrículas | `matricula_anual` | 275 |
| | `ficha_version` | 41 |
| | `requisito_documental` | 0 |
| Documentos | `documento` | 15 |
| Autorizaciones y retiros | `autorizacion` | 70 |
| | `retiro_autorizado` | 379 |
| | `contacto_emergencia` | 484 |
| Salud | `situacion_medica` | 74 |
| | `antecedente_salud` | 97 |
| Egreso (fase nueva) | `egreso_estudiante` | 0 |
| | `constancia_egreso` | 0 |
| Certificados | `certificado_emitido` | 9 |
| Personas del colegio | `funcionario` | 13 |
| Auditoría y alertas | `historial_cambios` | 3.171 |
| | `registros_acceso` | 1.638 |
| | `alerta_revision` | 2.032 |
| Cursos y años | `curso` | 18 |
| | `anio_escolar` | 1 (2027 activo) |

Notas del inventario:

1. Las tablas de Identity (`AspNet*`) tienen 16 usuarios y 9 roles con 99 permisos en `rol_permiso`.
2. Los archivos de las fichas y de los documentos **no están en la base**: viven en `App_Data/` fuera de `wwwroot`. Al cambiar de servidor hay que copiar esa carpeta y conservar la misma ruta relativa.
3. Las claves de `DataProtection` también viven en el servidor. Si no se copian, se cierran todas las sesiones y los enlaces firmados. Copiarlas.
4. El egreso y la constancia están en 0 filas: no hay datos que migrar de esa fase.
5. `alerta_revision` y las dos tablas de auditoría crecen solas. Son las que más pesan y las que se podan a 12 meses (política `docs/politica-retencion-datos.md`, R8 y R9).

---

## 2. Verificaciones ya hechas (no requieren instalar nada)

1. **La conexión no necesita cambios de código con un host local.** `ConexionBaseDatos.ConexionDirecta` sólo quita `-pooler` del host; si la cadena no lo trae, la devuelve intacta y `Elegir` se queda con la principal. Con `localhost` la lógica es inocua, como el plan pedía.
2. **El esquema está completo en los pasos 32 a 35.** Los cuatro archivos (`32-egreso-estudiante.sql`, `33-egreso-anulacion.sql`, `34-egreso-permiso-auditoria.sql`, `35-constancia-egreso.sql`) tienen su copia consolidada en `instalacion/07` a `10`. Una base local nueva los recibe sin pasos manuales extra.
3. **No hay migraciones pendientes de EF para el egreso**: las tablas nuevas son SQL de pasos, no migraciones.
4. **Las pruebas no dependen de la base**: la suite usa la base en memoria. Cambiar la cadena no la afecta.

---

## 3. Criterios de respaldo (propuesta, no decidida)

### 3.1. Metas propuestas

| Meta | Valor propuesto | Qué significa |
|---|---|---|
| Pérdida máxima de trabajo (RPO) | **1 día** con la opción A; segundos con la B | Cuánto se pierde si falla el servidor |
| Tiempo de vuelta (RTO) | **2 horas** | Cuánto tarda el portal en volver a operar |
| Copias probadas | **1 restauración por trimestre** | Una copia que no se prueba no cuenta |

Estos valores son una propuesta de trabajo. Dependen de la decisión 1 del plan.

### 3.2. Opciones

| Opción | Cómo funciona | Qué se pierde | Complejidad |
|---|---|---|---|
| **A · Copia diaria (recomendada)** | `pg_dump` cifrado cada noche, cargado en Neon | Hasta un día | Baja |
| B · Réplica continua | Replicación lógica del servidor hacia Neon | Segundos | Alta; hay que replicar a mano los cambios de estructura |

**Recomendación:** empezar con A. Pasar a B sólo si el colegio no acepta perder un día y Neon confirma por escrito que la replicación lógica está disponible en su plan.

### 3.3. Reglas que no se negocian

1. **Un solo lugar escribe:** el servidor del colegio. Neon es de sólo lectura salvo emergencia declarada.
2. Si se escribe en Neon durante una emergencia, **no se vuelve** al servidor sin comparar antes qué datos valen.
3. Toda copia se prueba restaurándola, no sólo generándola.
4. Las contraseñas de ambas bases viven fuera del repositorio (user-secrets en desarrollo, variables de entorno en el servidor).
5. La copia incluye `App_Data/` y las claves de `DataProtection`, no sólo la base.

---

## 4. Plan de corte (para ejecutar cuando exista autorización)

Sólo la parte 1 depende de instalar PostgreSQL. Las demás son de configuración.

| Paso | Qué se hace | Cómo se sabe que salió bien |
|---|---|---|
| 1 | Instalar PostgreSQL local y crear la base con `database/aplicar.sh` (o los tres archivos de `instalacion/`) | `SELECT 1` responde y las 42 tablas existen |
| 2 | Copiar la base de desarrollo con `pg_dump` y cargarla en la base local | Los conteos de la sección 1 coinciden |
| 3 | Copiar `App_Data/` y las claves de `DataProtection` | Las fichas y documentos se descargan desde la ficha |
| 4 | Cambiar `ConnectionStrings:Default` en user-secrets a `localhost` | El portal arranca y muestra el panel |
| 5 | Prueba de humo | Ver sección 4.1 |
| 6 | Si algo falla, reversa | Ver sección 5 |

### 4.1. Prueba de humo (obligatoria antes de dar el paso por bueno)

1. Abrir el panel de inicio y el panel TENS.
2. Abrir una ficha de alumno con documentos y descargar un PDF.
3. Generar una ficha de matrícula en borrador y descargar su PDF (sin confirmar).
4. Abrir el reporte de matrículas y el de egresados.
5. Iniciar sesión con Secretaría y con TENS.
6. Revisar el registro de la aplicación: sin errores de conexión.

---

## 5. Plan de reversa

**Cuándo se activa:** si la prueba de humo falla y no se corrige en 30 minutos, o si el portal no arranca con la base local.

1. Volver `ConnectionStrings:Default` a la cadena de Neon (guardada antes del cambio).
2. Reiniciar el portal.
3. Comprobar que el panel y una ficha abren.
4. Anotar qué falló y no repetir el corte sin corregirlo.

**Regla de oro:** durante el corte, **nadie escribe** en la base. Si hubo escrituras en la base local que se descartan, hay que registrar cuáles para volver a ingresarlas a mano. Por eso el corte se hace fuera del horario de matrícula.

---

## 6. Guion de medición de M6.2 (listo para ejecutar)

No se puede medir todavía: falta la base local. El guion queda listo.

1. En `appsettings.Development.json`, subir el registro de EF:
   `"Microsoft.EntityFrameworkCore.Database.Command": "Information"`.
2. Con la misma sesión y el mismo equipo, cargar **10 veces** el panel TENS (`/Panel` o `/Tens`) y **10 veces** una ficha (`/Alumnos/Detalle/{id}`), contra Neon y contra la base local.
3. Anotar por carga: comandos ejecutados y milisegundos totales. Usar el mismo alumno y el mismo año.
4. Promediar y descartar la primera carga (calentamiento).

| Corrida | Base | Vistas | Comandos (promedio) | ms (promedio) |
|---|---|---|---|---|
| 1 | Neon | Panel TENS | | |
| 2 | Neon | Ficha | | |
| 3 | Local | Panel TENS | | |
| 4 | Local | Ficha | | |

**Regla de decisión propuesta:** si la base local no mejora de forma clara, la decisión de mover la base se revisa antes de seguir con M6.3. El umbral exacto lo fija el sostenedor.

---

## 7. Lo que depende del usuario

| Pendiente | Qué se necesita |
|---|---|
| Instalar PostgreSQL (M6.1) | Autorización para instalar en el equipo. Hoy Docker está apagado y no hay `psql` |
| Medir (M6.2) | La base local del punto anterior |
| Mover el servidor a principal y Neon a respaldo (M6.3) | Decisiones 1 a 3: pérdida aceptable, quién administra, papel de Neon en una emergencia |
| Restauración de prueba (M7) | Una copia real hecha en M6.3 |

Nada de este documento se ejecutó. La base de desarrollo sigue siendo la única en uso.
