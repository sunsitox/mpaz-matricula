# Revisión de protección de datos · Ley 21.719

> **Documento específico.** La revisión legal completa del portal —Ley 19.628
> vigente, Ley 20.584, niñez, PIE, datos del personal, encargados y transferencia
> internacional— está en [`revision-legal-portal-mpaz.md`](revision-legal-portal-mpaz.md)
> (29-11-2026). Este archivo conserva el detalle de la Ley 21.719.

**Actualizado 26-11-2026 · Revisión interna.** La Ley 21.719 (nueva ley de
protección de la vida privada y de datos personales) rige desde el
**15-10-2027**, conforme a la Ley 21.855 (promulgada 19-11-2026, publicada
en Diario Oficial el 23-11-2026). Hasta esa fecha sigue vigente la Ley 19.628. El usuario lo mencionó como
“leyes 21.000 / seguridad y protección de datos”. Este documento deja
constancia de cómo está hoy el Portal de Matrícula MPAZ frente a esa
ley y qué falta para cumplirla. No sustituye asesoría legal.

## 1. Lo que el portal ya hace bien

| Exigencia práctica | Estado en el portal |
|---|---|
| Acceso solo con cuenta de funcionario, sin registro público | Sí: `Seguridad:ExigirInicioSesion=true`; no hay pestaña pública de registro (decisión 10 del documento de decisiones). |
| Acceso por rol y por área (mínimo necesario) | Sí: matriz de permisos `rol_permiso` por área/acción; cada bloque sensible de la ficha exige su permiso y, sin él, ni se consulta (S-02). |
| Auditoría de cada lectura y cambio | Sí: `registros_acceso` (lecturas) e `historial_cambios` (cambios, por trigger). Las fichas médicas del personal y las observaciones familiares también auditan. |
| Datos sensibles con protección reforzada | Sí: salud, PIE, judicial y medicación son áreas separadas; los archivos de documentos y fichas médicas se guardan fuera de `wwwroot`, con hash y descarga solo desde la ficha. |
| Sin cesión a terceros | Sí: no hay correo ni servicios externos de envío; el único canal externo es el web service de respaldo con token. |
| Conservación con plazos definidos | Sí, decisiones 13 a 15: la constancia académica es permanente; el expediente y los datos sensibles se conservan la matrícula vigente + 5 años; la auditoría y las alertas operativas, 12 meses (tabla en §4). |
| Documentos anteriores nunca se borran | Sí: un documento reemplazado queda inactivo, no se elimina. |
| Requisitos documentales no bloquean | Sí (decisión 11): `requisito_documental` con estado PENDIENTE no impide formalizar la matrícula (MAT-07). |

## 2. Brechas detectadas (a decidir con el colegio)

1. **Aviso de privacidad.** No hay un aviso visible que informe qué datos
   se tratan, con qué finalidad, por cuánto tiempo y ante quién se
   ejercen los derechos. Es el primer paso formal que exige la ley.
2. **Derechos de acceso, rectificación y oposición (ARCO).** No existe un
   flujo en el portal para que un apoderado o funcionario pida acceso,
   corrección o eliminación de sus datos; hoy todo pasa por Secretaría
   en papel. Hay que definir el procedimiento y los plazos.
3. **Plazos formales de conservación.** Resuelto en la propuesta del §4
   (decisiones 14 y 15, 03-12-2026): una tabla con plazo y destino por
   tipo de dato. Falta la firma del sostenedor y habilitar la poda de
   auditoría, porque `registros_acceso` y `historial_cambios` son hoy de
   solo inserción (triggers `trg_*_solo_insercion`).
4. **Responsable de datos.** No está designado un encargado de protección
   de datos ni un canal de contacto para solicitudes. Debe nombrarlo el
   sostenedor, no el portal.
5. **Datos del personal (fichas médicas).** Son datos sensibles de
   trabajadores; hoy solo UTP los ve, lo cual es correcto, pero falta
   definir quién puede pedir su eliminación al terminar la relación
   laboral y en qué plazo.
6. **Evaluación de impacto de datos sensibles.** Salud, PIE y judicial
   son datos sensibles reforzados; la ley puede exigir una evaluación
   previa documentada. No existe aún.
7. **Seguridad técnica a verificar antes del 15-10-2027:** respaldo
   probado con restauración (existe respaldo Neon, falta prueba de
   restauración documentada), control de sesiones y cierre por
   inactividad, y revisión de contraseñas/SSO.

## 3. Propuesta de cierre (no implementada en esta entrega)

1. Aprobar el aviso de privacidad y publicarlo en el portal.
2. Definir el procedimiento ARCO con plazos y responsable.
3. Firmar la tabla de retención de §4 (decisiones 13 a 15). Ya aprobada como política el 09-12-2026 en `documentacion/proyecto/politica-retencion-datos.md`: falta la firma de conocimiento del sostenedor.
4. Nombrar al responsable de datos del sostenedor.
5. Documentar la evaluación de impacto de salud/PIE/judicial.
6. Prueba de restauración de respaldo y revisión de sesiones.

Cuando el colegio apruebe los puntos 1–4, se implementan en el portal;
mientras tanto, el tratamiento actual (acceso por rol, auditoría,
sin cesión y con plazos de conservación) es la postura por defecto.

## 4. Tabla de retención propuesta

**Decisiones 14 y 15 · 03-12-2026.** Plazos definidos con criterio propio
del sostenedor, porque la ley exige fijarlos y publicarlos (art. 14 ter),
pero no impone una cifra general. Rigen en el portal apenas se aprueban y
se publican junto al aviso de privacidad.

| Dato | Se conserva | Al vencer | Motivo |
|---|---|---|---|
| **Constancia académica**: nombre, RUT, años, cursos, notas, situación final y folio de matrícula | **Permanente** | Nada: nunca se elimina | Es la prueba de los estudios cursados y el respaldo del libro de matrícula; un exalumno pide certificados décadas después |
| **Expediente de matrícula**: identificación, grupo familiar, apoderados, domicilio, contactos, documentos de identidad y autorizaciones | **Matrícula vigente + 5 años** desde el egreso o retiro | Se elimina, dejando intacta la constancia académica | Cinco años cubren la prescripción ordinaria de las acciones civiles (art. 2515 del Código Civil) y los certificados que se piden al salir; después ningún trámite del portal lo necesita |
| **Salud, PIE y situación familiar** de alumnos | Matrícula vigente + 5 años. Si el colegio presta atenciones de salud: **15 años** desde el último registro | Se elimina o se bloquea | Ley 20.584 art. 13 (15 años) solo si hay ficha clínica; si no, se rige por el expediente |
| **Medicación administrada** (registro administrativo) | Matrícula vigente + 5 años | Se elimina con el expediente | Es respaldo de la administración, no ficha clínica |
| **Ficha médica del personal** | Relación laboral + 5 años | Se elimina | Dato sensible del trabajador; cubre los plazos de reclamo laboral |
| **Auditoría**: `registros_acceso` y `historial_cambios` | **12 meses** | Se poda **una vez al año** | No hay plazo legal; 12 meses bastan para investigar un incidente del año en curso |
| **Resumen técnico de alertas** (`alerta_revision`) | **12 meses** | Se poda una vez al año (paso 22) | Es telemetría operativa, no evidencia |
| **Documento reemplazado** en el expediente | Igual que el expediente | Se elimina con él | Ya no se borra al reemplazarse: queda inactivo y auditable |

**Por qué el expediente en 5 años y no más.** Es el único plazo que
combina tres cosas: cubre la ventana en que todavía se puede reclamar por
una matrícula, alcanza para los certificados que se piden al egresar y
—al separar la constancia académica— deja el historial disponible para
siempre. Con 5 años ningún trámite del portal se afecta: la ficha del
egresado sigue mostrando su historial, su insignia y sus certificados,
porque eso vive en la constancia académica y no en el expediente.

**Cómo se aplica sin romper nada.** El plazo no se ejecuta borrando
filas: el expediente se marca como vencido, se eliminan sus anexos
(documentos, salud, PIE, autorizaciones) y se conserva la constancia
académica y la auditoría del propio borrado. La poda se revisa una vez al
año, junto con la de alertas, y la decide el sostenedor, no el portal.

**Pendiente de implementación.** Hoy el portal no elimina nada: la
auditoría es de solo inserción y no existe el proceso de vencimiento del
expediente. Falta un paso SQL que habilite la poda anual de auditoría y un
proceso programado que marque los expedientes vencidos. Ambos se
desarrollan cuando el sostenedor firme la tabla.
