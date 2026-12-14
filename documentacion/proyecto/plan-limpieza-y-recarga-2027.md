# Plan de limpieza y recarga — año escolar 2027

**Estado: planificado. No ejecutado.**
Corte: 12-12-2026. Base: `mpaz` (Neon), esquema `mpaz_matricula`.

El objetivo es dejar las tablas de datos vacías y volver a cargar sólo los
alumnos con la mayoría de sus campos completos. Los catálogos, los permisos y
las cuentas del personal se conservan.

---

## 1. Qué significa «mejor estado»

Cada alumno se puntúa sobre **15 campos**. Un punto por campo con dato.

| Grupo | Campos (1 punto cada uno) |
| --- | --- |
| Alumno (7) | nombres, apellido paterno, apellido materno, fecha de nacimiento, nacionalidad, domicilio, comuna |
| Apoderado principal (5) | nombres, apellidos, teléfono, correo, domicilio |
| Contacto de emergencia (1) | al menos uno vigente y con teléfono |
| Salud (1) | declaración de situación médica registrada (Sí o No) |
| Ficha (1) | ficha del año generada |

**Corte propuesto: 12 de 15 (80 %).** Además son obligatorios: nombres,
apellidos, RUN con dígito verificador válido, fecha de nacimiento, curso y
apoderado principal con teléfono. Sin uno de ellos el alumno no entra, aunque
llegue a 12 puntos.

### Situación actual, sólo como referencia

Alumnos con matrícula 2027 no anulada: **266**.

| Puntaje | Alumnos |
| --- | --- |
| 15 | 4 |
| 14 | 48 |
| 13 | 130 |
| 12 | 40 |
| 11 | 5 |
| 9 | 4 |
| 8 | 19 |
| Sin apellido paterno (puntaje nulo) | 16 |

Con el corte en 12 pasan **222 alumnos** (83 %). Quedan fuera 44.

El puntaje se aplica a la **fuente nueva**, no a la base actual. La tabla de
arriba sólo muestra cuántos cumplirían hoy la regla.

---

## 2. Qué se conserva

| Tabla | Filas hoy | Motivo |
| --- | --- | --- |
| `anio_escolar` | 2 | 2027 activo y 2028 abierto |
| `curso` | 18 | catálogo |
| `comuna` | 6 | catálogo |
| `rol` | 9 | catálogo |
| `rol_permiso` | 107 | matriz de permisos |
| `funcionario` | 13 (9 activos) | personal del colegio; los 4 de demostración están inactivos |
| `funcionario_rol` | 13 | roles del personal |
| `plantilla_autorizacion` | 3 | textos de imagen, convivencia y PIE |
| `ficha_salud_funcionario` | 4 | salud del personal |
| `ficha_medica_funcionario` | 0 | salud del personal |
| `AspNetUsers` | 9 | cuentas genéricas de `credenciales.txt` (ADMIN_TI + una por rol) |
| `AspNetUserClaims` | según las 9 | claims de esas cuentas |
| `__EFMigrationsHistory` | 3 | control de migraciones |

---

## 3. Qué se borra

| Tabla | Filas hoy | Contenido |
| --- | --- | --- |
| `administracion_medicamento` | 0 | dosis administradas |
| `antecedente_apoyo` | 30 | apoyos PIE |
| `antecedente_salud` | 97 | declaración de salud |
| `atencion_tens` | 4 | atenciones de enfermería |
| `autorizacion` | 71 | consentimientos |
| `autorizacion_alcance` | 90 | canales autorizados |
| `certificado_emitido` | 9 | certificados |
| `constancia_egreso` | 0 | constancias de egreso |
| `contacto_emergencia` | 484 | contactos |
| `documento` | 15 | fichas firmadas escaneadas |
| `egreso_estudiante` | 1 | egresos |
| `estudiante` | 276 | alumnos |
| `estudiante_persona` | 476 | vínculos con apoderados |
| `ficha_version` | 42 | fichas generadas |
| `matricula_anual` | 276 | matrículas |
| `nota_retiro` | 0 | notas de retiro |
| `observacion_situacion_familiar` | 1 | observaciones familiares |
| `persona` | 390 | apoderados y firmantes |
| `prescripcion` | 0 | órdenes médicas |
| `requisito_documental` | 0 | requisitos por matrícula |
| `restriccion_familiar` | 1 | restricciones |
| `retiro_autorizado` | 379 | personas autorizadas a retirar |
| `situacion_medica` | 74 | condiciones médicas |
| `import_carga_2026` | 255 | carga cruda de la fuente |
| `historial_cambios` | 3.217 | auditoría de cambios |
| `registros_acceso` | 1.727 | auditoría de accesos |
| `alerta_revision` | 2.279 | resumen técnico de alertas |

También se vacía `folio_secuencia` (2 filas) para que los folios vuelvan a
`MP-2027-00001`.

**Advertencia:** `historial_cambios` y `registros_acceso` son la auditoría del
portal. Al vaciarlas se pierde el registro de quién vio y cambió qué. Se
recomienda respaldarlas aparte antes de borrarlas.

**Archivos:** las 15 fichas firmadas tienen su archivo en `App_Data/documentos`
(o en la ruta de `Documentos:RutaBase`). Al borrar `documento` quedan archivos
huérfanos. Hay que respaldar y vaciar esa carpeta.

**Cuentas:** ya limpias el 12-12-2026. Se eliminaron las 10 cuentas que no
estaban en `credenciales.txt` (6 sin funcionario y 4 de demostración) y los 4
funcionarios de demostración quedaron inactivos para que el portal no les cree
cuenta otra vez al arrancar. Queda la cuenta de Administración TI y se cargan
las cuentas reales del colegio.

---

## 4. Cómo se borra

Casi todas las tablas de datos tienen un trigger que **bloquea `DELETE`**
(`documento`, `ficha_version`, `autorizacion`, `prescripcion`,
`administracion_medicamento`, `atencion_tens`, `historial_cambios`,
`registros_acceso`). Por eso se usa `TRUNCATE`, que no dispara esos triggers.

```sql
-- NO EJECUTAR SIN RESPALDO Y CON EL PORTAL DETENIDO.
begin;

truncate table
    administracion_medicamento,
    antecedente_apoyo,
    antecedente_salud,
    atencion_tens,
    autorizacion,
    autorizacion_alcance,
    certificado_emitido,
    constancia_egreso,
    contacto_emergencia,
    documento,
    egreso_estudiante,
    estudiante,
    estudiante_persona,
    ficha_version,
    historial_cambios,
    import_carga_2026,
    matricula_anual,
    nota_retiro,
    observacion_situacion_familiar,
    persona,
    prescripcion,
    registros_acceso,
    requisito_documental,
    restriccion_familiar,
    retiro_autorizado,
    situacion_medica,
    alerta_revision
restart identity cascade;

delete from folio_secuencia;

commit;
```

`restart identity` devuelve los identificadores a 1. `cascade` resuelve las
claves foráneas sin importar el orden.

---

## 5. Antes de ejecutar

1. Respaldo completo: `pg_dump -Fc -d mpaz -f respaldo-antes-de-limpieza.dump`.
2. Copia de seguridad de la carpeta de documentos.
3. Ensayo sobre una base de prueba, no sobre la del colegio.
4. Aviso a Secretaría, Dirección e Inspectoría: durante la limpieza no se usa
   el portal.
5. Detener el portal. Si sigue abierto, el proceso de alertas y la auditoría
   escriben en las tablas vacías.
6. Exportar a un archivo aparte la lista de alumnos elegidos y sus datos, para
   poder recargarlos.

---

## 6. Procedimiento

1. Respaldo y ensayo aprobados.
2. Detener el portal y confirmar que no hay sesiones activas.
3. Ejecutar el bloque de la sección 4 en una transacción.
4. Revisar la verificación de la sección 7. Si algo no cuadra, `rollback`.
5. Vaciar la carpeta de documentos.
6. Cargar la selección de alumnos (sección 8).
7. Revisar los conteos después de la carga.
8. Reiniciar el portal y avisar al colegio.

---

## 7. Verificación después del borrado

Todas deben dar 0:

```sql
select
  (select count(*) from estudiante) as estudiantes,
  (select count(*) from matricula_anual) as matriculas,
  (select count(*) from persona) as personas,
  (select count(*) from autorizacion) as autorizaciones,
  (select count(*) from documento) as documentos,
  (select count(*) from alerta_revision) as alertas;
```

Y los catálogos deben seguir igual: `curso` 18, `comuna` 6, `rol` 9,
`rol_permiso` 107, `funcionario` 13, `plantilla_autorizacion` 3.

---

## 8. Recarga

1. Corregir en la fuente los datos ya listados en `pendientes-colegio`:
   120 RUN con dígito verificador malo, 23 alumnos sin apoderado principal,
   9 fichas sin vínculo y 4 sin teléfono de emergencia.
2. Aplicar el corte de 15 campos a la fuente. Cargar sólo los que pasan.
3. Orden de carga: `estudiante` → `persona` y `estudiante_persona` →
   `matricula_anual` → `contacto_emergencia` → `antecedente_salud` y
   `situacion_medica` → `retiro_autorizado` → `restriccion_familiar`.
4. Las fichas, autorizaciones y documentos se generan de nuevo en el portal.
   No se cargan desde la fuente.
5. Validar a cada alumno el día de la matrícula, con el apoderado delante.

---

## 9. Vuelta atrás

La limpieza no se puede deshacer. Sólo se vuelve con el respaldo:

```bash
pg_restore -d mpaz --clean --if-exists respaldo-antes-de-limpieza.dump
```

Por eso el ensayo en una base de prueba es obligatorio.

---

## 10. Riesgos y decisiones abiertas

| Tema | Qué decidir |
| --- | --- |
| Auditoría | ¿Se borra `historial_cambios` y `registros_acceso`, o se archivan aparte? |
| Corte | ¿Se confirma 12 de 15, o se sube a 13 (182 alumnos) para exigir más? |
| Autorizaciones | Vencen a los 30 días. ¿Se cargan las históricas o sólo las que se firmen de nuevo? |
| Folios | Al reiniciar la secuencia, los folios impresos antes no coinciden con los nuevos. Conviene conservar una copia en papel o PDF. |
| Fecha | La limpieza debe hacerse antes de la matrícula y con el colegio avisado. |
| Selección | ¿Quién revisa y aprueba la lista de los alumnos que se cargan? |
| Funcionarios demo | Los 4 inactivos (`Video Demo`, `MOCK PERSONAL…`) siguen en la tabla. ¿Se eliminan en la limpieza? |
