# Revisión legal del Portal de Matrícula MPAZ

**Corte: 29-11-2026 · Revisión interna del equipo, no asesoría jurídica.**
Este documento amplía `documentacion/proyecto/revision-ley-21719.md`: aquel mira sólo la Ley 21.719;
éste cubre **todo el marco que toca al portal** y lo cruza con lo que el sistema
guarda y expone hoy.

La conclusión de fondo: el portal está bien construido en control de acceso y
auditoría, pero **no tiene documentada la base legal de los datos sensibles que
trata**. Eso ya es exigible con la Ley 19.628 vigente, no recién en 2027. Además,
la Ley 21.719 incorpora una prohibición específica sobre datos de salud
recolectados en el ámbito educativo (art. 16 bis inciso 3) que afecta de lleno al
módulo de medicación y a la ficha médica, y que la revisión anterior no
consideraba.

---

## 1. Resumen ejecutivo

1. **Vigencia.** Hasta el **14-10-2027** rige la Ley 19.628. La Ley 21.719 rige
   desde el **15-10-2027** por la Ley 21.855 (promulgada 19-11-2026, publicada
   23-11-2026), que cambió la fecha original del 01-12-2026 y amplió el Consejo
   Directivo de la Agencia. Las obligaciones de fondo no cambiaron: postergar la
   fecha no reduce lo que hay que hacer, sólo el plazo.
2. **La brecha principal no es el aviso de privacidad.** Es que la ficha de
   matrícula **recolecta datos de salud, PIE y situación judicial sin una base de
   licitud documentada ni un consentimiento para su tratamiento**. Hoy eso choca
   con el art. 10 de la Ley 19.628; desde 2027, con los arts. 16 y 16 bis de la
   Ley 21.719.
3. **El módulo de medicación es el punto más delicado.** El art. 16 bis inciso 3
   prohíbe tratar datos de salud recolectados en el ámbito educativo salvo que una
   ley lo autorice expresamente en casos calificados. Un colegio no es prestador
   de salud: la ficha médica escolar, la prescripción transcrita y el registro de
   dosis quedan expuestos a una calificación de infracción grave (art. 34 ter g),
   agravada por tratarse de menores.
4. **Hay dos brechas operativas inmediatas**, independientes de la ley nueva:
   el web service externo recibe la **contraseña del funcionario en claro**, y
   `credenciales.txt` **sigue en el historial de git** aunque ya no esté trackeado.
5. **El colegio aparece nombrado en la ley.** El art. 16 quáter cierra con una
   obligación especial de los establecimientos educacionales de velar por el uso
   lícito y la protección de los datos de niños, niñas y adolescentes. No es un
   ruego: es la norma que fija el estándar de cuidado del sostenedor.

---

## 2. Qué datos trata el portal

Inventario tomado del modelo (`MarcelaPaz.Domain/Entidades`) y del DDL. La
columna «base de licitud» es la que **debería** constar por escrito; hoy no está
documentada en ninguna parte.

| Categoría | Dónde vive | Calificación | Base de licitud propuesta | Estado |
| --- | --- | --- | --- | --- |
| Identificación del estudiante (RUN/IPE, nombres, nacimiento, nacionalidad) | `estudiante` | Personal; nacionalidad puede revelar origen étnico | Obligación legal (matrícula, certificados, reporte al MINEDUC) | Sin documento |
| Domicilio, comuna, salida sola | `estudiante` | Personal | Obligación legal / interés del menor | Sin documento |
| Apoderados: RUN, teléfono, correo, domicilio, **escolaridad** | `persona`, `estudiante_persona` | Personal; escolaridad es indicador socioeconómico (sensible desde 2027) | Obligación legal + necesidad operativa | Sin justificar el campo |
| Contactos de emergencia y retiros autorizados | `contacto_emergencia`, `retiro_autorizado` | Personal de terceros | Interés vital del menor | Sin documento |
| **Salud**: alergias, condiciones, tratamiento, contacto sanitario | `antecedente_salud`, `situacion_medica` | **Sensible** | Consentimiento expreso del representante (art. 10 Ley 19.628; art. 16 Ley 21.719) | **No hay consentimiento** |
| **Medicación**: prescripción, dosis administradas | `prescripcion`, `administracion_medicamento` | **Sensible**, recolectado en ámbito educativo | Zona prohibida por art. 16 bis inc. 3 desde 2027 | **Riesgo alto** |
| **PIE**: participa, diagnóstico, apoyos | ficha (paso 6) | **Sensible** (salud/educación) | Consentimiento + normativa PIE (Decreto 170) | **No hay consentimiento** |
| **Restricciones familiares/judiciales** | `restriccion_familiar` | **Sensible** (vida privada) | Interés superior del niño / orden judicial | Sin documento |
| Observaciones de situación familiar | `observacion_situacion_familiar` | Sensible (vida privada) | Interés superior + equipo competente | Sin documento |
| Documentos: cédula, orden médica, ficha firmada | `documento` (fuera de `wwwroot`) | Personal / sensible según área | Necesidad + consentimiento | Control técnico OK |
| Autorizaciones: imagen, convivencia, medicación, paracetamol | `autorizacion`, `autorizacion_alcance` | Personal / sensible | Consentimiento específico y revocable | Parcial |
| Certificados emitidos (folio, hash, alumno, curso) | `certificado_emitido` | Personal | Obligación legal + validación pública | Aceptable con controles |
| Funcionarios: cuenta, rol, correo | Identity / `funcionario` | Personal | Relación laboral | OK |
| **Ficha de salud del funcionario**: previsión, alergias, transfusiones, **motivo religioso** | `ficha_salud_funcionario` | **Sensible**, recolectado en ámbito laboral | Obligaciones laborales/previsionales, proporcionalidad | **Excede lo necesario** |
| Auditoría: lecturas y cambios | `registros_acceso`, `historial_cambios` | Personal de funcionarios y alumnos | Obligación de seguridad y trazabilidad | OK, falta retención |

---

## 3. Marco normativo aplicable

### 3.1 Vigente hoy

| Norma | Qué exige | Cómo toca al portal |
| --- | --- | --- |
| **Constitución, art. 19 N°4** | Respeto a la vida privada, la honra y la protección de datos personales | Marco general de todo el tratamiento |
| **Ley 19.628** arts. 2 f) y g), 4, 9, 10, 12, 13, 20 y 23 | Datos sensibles sólo con ley, consentimiento o beneficio de salud; finalidad; derechos de información, modificación, eliminación y bloqueo; deber de cuidado y responsabilidad por daño | Es la norma que **hoy** obliga. El art. 10 es el que la ficha incumple |
| **Ley 20.584** arts. 12 y 13 | Ficha clínica: reserva, acceso sólo del titular o su representante legal, conservación mínima de 15 años | No obliga al colegio como prestador, pero es el estándar de referencia para salud |
| **Ley 21.430** | Interés superior del niño y autonomía progresiva | Criterio de decisión en todo lo que afecte a menores |
| **Ley 20.370 (LGE), Ley 20.845, Ley 20.248 (SEP)** | Matrícula, inclusión, prioridad escolar; reporte de datos al MINEDUC | Base legal para los datos de matrícula y para el reporte oficial |
| **Decreto 170/2009 y Ley 20.422** | Evaluación y apoyos del PIE | Base para los antecedentes de PIE, acotada a lo que exige el programa |
| **Ley 21.545 (TEA)** | Medidas de inclusión y resguardo de la condición | Refuerza el carácter reservado del diagnóstico |
| **Ley 19.968** | Reserva de materias de familia | Aplica a restricciones y antecedentes judiciales |
| **Ley 16.744 y Código del Trabajo** arts. 154 y 184 | Obligaciones de seguridad y salud laboral | Única base posible para datos de salud del personal, y sólo en lo pertinente al cargo |
| **Constitución 19 N°4 y Ley 17.336** | Derecho a la propia imagen | Autorización de imagen, separada del consentimiento de datos |

### 3.2 Desde el 15-10-2027 (Ley 21.719, modificada por la Ley 21.855)

| Artículo | Qué exige |
| --- | --- |
| 3 | Principios: finalidad, proporcionalidad, calidad, responsabilidad, seguridad, transparencia, conservación limitada |
| 12 y 13 | Consentimiento libre, informado, específico, inequívoco y revocable; bases de licitud alternativas |
| 14 quinquies | Deber de seguridad; **la carga de la prueba es del responsable** |
| 14 sexies | Notificar brechas a la Agencia sin dilaciones; también a cada titular si hay datos sensibles o de menores de 14 |
| 15 y 15 bis | Confidencialidad y **contrato de encargo** con proveedores que tratan datos |
| 15 ter | Evaluación de impacto previa en tratamientos de alto riesgo |
| 16 | Datos sensibles: consentimiento expreso; excepciones tasadas |
| **16 bis** | Salud y perfil biológico: sólo para fines de leyes sanitarias; **prohíbe tratar salud recolectada en el ámbito educativo o laboral** salvo ley expresa en casos calificados |
| **16 quáter** | Menores: interés superior y autonomía progresiva; <14 consentimiento del apoderado; 14-15 sensibles también del apoderado; **obligación especial de los establecimientos educacionales** |
| 27 y 28 | Transferencia internacional: país adecuado, cláusulas contractuales o normas corporativas |
| 34 ter g) / 34 quáter e) | Tratar datos de NNA con infracción es **grave**; hacerlo a sabiendas es **gravísima** |
| 35 | Multas de hasta 5.000, 10.000 y 20.000 UTM; hasta el triple por reincidencia |
| 50 | El delegado de protección de datos es facultativo |

---

## 4. Hallazgos

Severidad según el mismo criterio de la auditoría de seguridad interna:
crítico = expone datos sensibles o deja el tratamiento sin base legal; alto =
incumple una obligación exigible; medio = debilidad que agrava el riesgo; bajo =
mejora recomendada.

### L-01 · Crítico · No hay base de licitud ni consentimiento para datos sensibles

**Evidencia.** El paso 7 de la ficha (`Views/Ficha/Paso7.cshtml`) sólo pide
autorización de **imagen** y de **convivencia**; el paso 6 agrega el paracetamol.
No existe un tipo de autorización de «tratamiento de datos» en
`plantilla_autorizacion` (sólo `IMAGEN`, `CONVIVENCIA`, `MEDICACION`), ni aviso de
privacidad, ni registro de quién consintió qué y cuándo. La casilla del paso 8
(«Confirmo que revisé con el apoderado…») es un control interno del funcionario,
no un consentimiento del titular.

**Impacto.** La salud, el PIE y las restricciones judiciales se tratan sin la
base que exige el art. 10 de la Ley 19.628 (**hoy**), y sin la del art. 16 de la
Ley 21.719 (desde 2027). Es la brecha que habilita todas las demás.

**Acción.**
1. Definir por escrito la base de licitud de cada categoría (§2).
2. Agregar al asistente un paso de **aviso de privacidad + consentimiento
   expreso** para salud, PIE y antecedentes familiares/judiciales, con versión
   del texto, fecha, quién firma y su RUN.
3. Separar los consentimientos **opcionales** (imagen, convivencia) de los
   necesarios para matricular: ninguno puede condicionar la matrícula.
4. Registrar la revocación con fecha y motivo (ya existe para imagen; falta para
   datos).

### L-02 · Crítico · Datos de salud recolectados en el ámbito educativo

**Evidencia.** La ficha médica (`antecedente_salud`, `situacion_medica`), la
prescripción (`prescripcion`) y el registro de dosis (`administracion_medicamento`)
son datos de salud de menores recolectados por el colegio. El art. 16 bis inciso
3 de la Ley 21.719 dice, textual:

> «Se prohíbe el tratamiento y la cesión de los datos relativos a la salud y al
> perfil biológico de un titular […] cuando los datos o muestras han sido
> recolectados en el ámbito laboral, educativo, deportivo, social, de seguros, de
> seguridad o identificación, salvo que la ley expresamente autorice su
> tratamiento en casos calificados y que se refiera a alguno de los casos
> mencionados en este artículo.»

**Impacto.** Desde el 15-10-2027 el diseño actual del registro clínico escolar
podría ser ilícito con independencia de que el apoderado firme. La multa por
tratar datos de NNA con infracción es grave (art. 34 ter g) y gravísima si es a
sabiendas (art. 34 quáter e).

**Acción.** Dictamen jurídico del sostenedor **antes** de habilitar medicación en
producción, y mientras tanto reducir el diseño a lo indispensable:
1. Conservar de la orden médica **sólo el documento original** recibido del
   apoderado, sin transcribir diagnóstico ni tratamiento a tablas propias.
2. Mantener en el sistema únicamente lo necesario para una emergencia: alergias,
   si requiere salir al baño, contacto sanitario y autorización de administración.
3. Tratar el registro de dosis como **registro administrativo de administración**,
   no como ficha clínica (ver L-12).
4. Evaluar si el detalle clínico debe vivir en el prestador de salud y el colegio
   limitarse a verificar la autorización.

### L-03 · Alto · Ficha de salud del personal: excede lo necesario y roza datos religiosos

**Evidencia.** `FichaSaludFuncionario` guarda sistema de salud, centro preferente,
seguro complementario, alergias, enfermedades crónicas, medicamentos frecuentes y
**aceptación de transfusión con su motivo** (que revela convicciones religiosas).

**Impacto.** Es salud recolectada en el ámbito laboral (misma prohibición del art.
16 bis inciso 3) y creencia religiosa, dato sensible del art. 2 g). El
consentimiento del trabajador es débil por subordinación: la base debe ser una
obligación laboral concreta, no una firma.

**Acción.** Reducir la ficha a contacto de emergencia, previsión y restricciones
laborales pertinentes al cargo; derivar el detalle clínico al organismo
administrador (mutual). Eliminar el motivo de transfusión.

### L-04 · Alto · El apoderado que firma no siempre es el representante legal

**Evidencia.** `EstudiantePersona` guarda `Parentesco` (MADRE/PADRE/OTRO),
`Vinculo` y `TipoApoderado` (PRINCIPAL/SECUNDARIO), pero no quién ejerce el
**cuidado personal** ni quién es representante legal. El paso 7 pide «el
apoderado» sin distinguir.

**Impacto.** El art. 16 quáter exige el consentimiento de los padres,
representante legal o quien tenga el cuidado personal. Ser apoderado escolar no
acredita esa calidad. Si hay dos apoderados con criterios distintos, el sistema
no tiene regla.

**Acción.** Registrar la calidad jurídica del firmante, definir qué hacer ante
desacuerdo y dejar constancia de la documentación que la acredita.

### L-05 · Alto · Conservación indefinida sin plazos ni bloqueo

**Evidencia.** La decisión 13 del colegio («no se borra nada») se aplicó al
expediente y a la auditoría; sólo se poda `alerta_revision` a 12 meses (paso 22).
Desde el 03-12-2026 rige la propuesta de plazos de las decisiones 14 y 15
(`revision-ley-21719.md` §4): constancia académica permanente, expediente 5 años
tras el egreso o retiro, auditoría y alertas 12 meses. Falta la firma del
sostenedor y el paso SQL que permita podar la auditoría, hoy de solo inserción.

**Impacto.** «Por ley se conservan» no es exacto: no existe una regla general que
obligue a conservar todo para siempre. La Ley 21.719 exige conservación limitada
al fin, y la 19.628 ya impone finalidad. La conservación indefinida de datos
sensibles de menores es, por sí sola, un riesgo.

**Acción.** Tabla de retención aprobada por el sostenedor por tipo de dato
(matrícula, ficha, salud, documentos, funcionarios, auditoría, certificados), con
**bloqueo** en lugar de borrado cuando haya obligación de conservar. La propuesta
ya está redactada en `revision-ley-21719.md` §4 (decisiones 14 y 15): constancia
académica permanente y expediente 5 años tras el egreso. El mínimo de 15 años de
la Ley 20.584 sirve de referencia para salud, no como obligación del colegio.

### L-06 · Alto · Encargados y transferencia internacional sin contrato ni análisis

**Evidencia.** La base vive en **Neon** y la publicación pasa por **Cloudflare**;
el web service `api.empaz.cl` recibe datos de funcionarios. No hay contrato de
encargo ni análisis de transferencia en el repositorio.

**Impacto.** Desde 2027, el art. 15 bis exige contrato con cada encargado y los
arts. 27-28 exigen una vía para la transferencia internacional. Hoy, el deber de
cuidado del art. 23 ya obliga a elegir y controlar al proveedor. La afirmación
«sin cesión a terceros» del documento anterior es imprecisa: no hay cesión, pero
sí encargados.

**Acción.** Contrato de encargo con Neon y Cloudflare, registro de la ubicación de
los datos y de los respaldos, y análisis de transferencia con cláusulas
contractuales.

### L-07 · Alto · La contraseña del funcionario viaja al web service externo

**Evidencia.** `Servicios/RegistroWebService.cs` serializa
`{ nombre, correo, contrasena }` y lo envía a `https://api.empaz.cl/api/registro/`.

**Impacto.** Se replica una credencial en un segundo sistema y se expone en
tránsito, en memoria y potencialmente en logs. Va contra el deber de seguridad
(art. 14 quinquies desde 2027; art. 23 hoy) y contra la práctica mínima de no
compartir contraseñas.

**Acción.** Dejar de enviar la contraseña: usar invitación con token de un solo
uso o SSO. Si el web service no se usa, retirar la integración. Rotar las claves
afectadas.

### L-08 · Medio · Credenciales en el historial de git

**Evidencia.** `git log --all` muestra
`mpaz-matricula/database/datos-prueba/credenciales.txt` en los commits `f451739`
y `dcb30fe`. Hoy está ignorado y no trackeado, pero sigue en el historial.

**Impacto.** Un clon del repositorio recupera las claves. Es un incidente de
seguridad latente, agravado si el repositorio se comparte con el colegio.

**Acción.** Rotar todas las claves que aparecieron (aunque sean de prueba) y
decidir si se purga el historial. La rotación es obligatoria; la purga, recomendable.

### L-09 · Medio · Sin aviso de privacidad ni procedimiento de derechos

**Evidencia.** No hay aviso en el portal ni flujo para acceso, rectificación,
eliminación, oposición o bloqueo; todo pasa por Secretaría en papel.

**Impacto.** El art. 12 de la Ley 19.628 ya reconoce esos derechos y el art. 9
exige informar la finalidad. Desde 2027 se suman portabilidad y oposición.

**Acción.** Publicar el aviso, definir canal y plazo, y dejar registro de cada
solicitud y su respuesta. No hace falta un módulo nuevo: basta un formulario y un
libro de solicitudes.

### L-10 · Medio · Sin procedimiento de brechas

**Evidencia.** No hay registro de incidentes ni ruta de notificación.

**Impacto.** El art. 14 sexies obliga a avisar a la Agencia sin dilaciones y, si
hay datos sensibles o de menores de 14, **también a cada familia**. Casi todo el
padrón es menor de 14: cualquier brecha relevante termina en comunicación
individual.

**Acción.** Procedimiento escrito con responsables, registro de incidentes y
plantilla de comunicación.

### L-11 · Medio · Datos reales en el ambiente de trabajo

**Evidencia.** La base de desarrollo mezcla el registro real de estudiantes con
matrículas de demostración; las capturas del manual tuvieron que anonimizarse
antes de fotografiar. La importación real está correctamente fuera del
repositorio (`importacion/` ignorado).

**Impacto.** Usar datos reales para desarrollo y pruebas excede la finalidad de
la matrícula y multiplica la superficie de exposición. El art. 5 de la Ley 21.719
(calidad y proporcionalidad) y el deber de seguridad lo desaconsejan.

**Acción.** Reiniciar la base antes de matrícula y trabajar sólo con el mock;
documentar el procedimiento de anonimización ya usado para las capturas.

### L-12 · Medio · La validación pública del certificado entrega nombre y curso

**Evidencia.** `CertificadosController.ResolverAsync` devuelve, sin autenticación,
nombre completo, curso, año, folio y vigencia a quien tenga el código o escanee
el QR. No entrega RUN.

**Impacto.** Es el fin propio del certificado y el dato está minimizado, pero
cualquiera que fotografíe el papel ve el nombre del alumno. No hay límite de
intentos ni registro de consultas.

**Acción.** Documentarlo como divulgación intencional y mínima, agregar límite de
tasa y registrar la consulta. Mantener fuera el RUN y cualquier dato de salud.

### L-13 · Bajo · Sin evaluación de impacto

**Evidencia.** No existe EIPD para salud, PIE y antecedentes judiciales de menores.

**Impacto.** El art. 15 ter la exige en tratamientos de alto riesgo; un colegio no
es «a gran escala», pero el tratamiento de datos sensibles de menores sin
consentimiento entra en zona de riesgo. Omitirla cuando corresponde es gravísima.

**Acción.** Documento breve de evaluación, aunque sea interno, antes de 2027.

### L-14 · Bajo · Afirmaciones legales imprecisas en el código y la documentación

**Evidencia.** El comentario de `Medicacion.cs` afirma que el registro de dosis es
«un registro de ficha clínica: Ley 20.584 arts. 12-13 y Decreto 41». El documento
`revision-ley-21719.md` dice «sin cesión a terceros».

**Impacto.** Un comentario no obliga, pero una afirmación legal errónea se copia a
la documentación de entrega y al contrato. El colegio **no** es prestador de
salud: no le aplican la ficha clínica ni el Decreto 41.

**Acción.** Corregir el encuadre: registro administrativo de administración de
medicamentos, con retención definida por el sostenedor; y precisar que Neon y
Cloudflare son encargados de tratamiento.

---

## 5. Lo que el portal ya hace bien

| Control | Valor legal |
| --- | --- |
| Acceso sólo con cuenta de funcionario, sin registro público | Reduce la exposición y permite atribuir cada acceso |
| Permisos por área y acción, aplicados en el servidor | Base del principio de mínimo privilegio y del art. 13 de la Ley 20.584 (personal no vinculado no accede) |
| Auditoría de lecturas, búsquedas, cambios y denegaciones | Evidencia del deber de seguridad y de trazabilidad |
| Datos sensibles en tablas y áreas separadas | Facilita la minimización y el control por rol |
| Documentos fuera de `wwwroot`, con hash y descarga controlada | Protección técnica de datos sensibles |
| Autorizaciones revocables con fecha, motivo y responsable | Cumple la revocabilidad del consentimiento |
| Certificado con folio y código hash; anulado no valida | Evita falsificación y acota la divulgación |
| Sin analítica, correo masivo ni terceros de marketing | Menos cesiones y menos transferencias |
| Rol de base con privilegios mínimos y auditoría sólo-inserción | Integridad de la evidencia |
| Arranque que falla cerrado y cabeceras de seguridad | Deber de seguridad (art. 14 quinquies desde 2027) |
| Importación real y datos de alumnos fuera del repositorio | Ya implementado y verificado |

---

## 6. Lo que no aplica (para no sobrecumplir)

| Norma | Por qué no aplica |
| --- | --- |
| **Ley 20.584** como régimen propio | El colegio no es prestador institucional de salud. Sus arts. 12-13 sirven de referencia, no de obligación directa |
| **Decreto 41/2012 (ficha clínica)** | Reglamento para prestadores de salud |
| **Ley 20.285 (transparencia)** | Sólo órganos públicos; el sostenedor es privado. Cambiaría si se municipaliza |
| **Ley 21.663 (ciberseguridad)** | El colegio no es operador de importancia vital; sus proveedores cloud sí tienen obligaciones propias |
| **Ley 19.496 (consumidor)** | No hay relación de consumo en la matrícula |
| **Delegado de protección de datos obligatorio** | El art. 50 lo hace facultativo; sí es obligatorio identificar al responsable y un canal |
| **Decisiones automatizadas** | Las alertas programadas no producen efectos jurídicos; no requieren revisión humana especial |

---

## 7. Decisiones que debe tomar el sostenedor

Ninguna de estas decisiones las puede tomar el equipo técnico solo:

1. **Base de licitud por categoría** de dato (matriz del §2), firmada.
2. **Alcance de la ficha médica escolar**: ¿se mantiene en el colegio o se limita
   a emergencia y se deriva al prestador?
3. **Texto del aviso de privacidad** y del consentimiento de datos sensibles.
4. **Tabla de retención** por tipo de dato, con bloqueo en lugar de borrado.
5. **Responsable del tratamiento y canal** para solicitudes de apoderados y
   funcionarios.
6. **Representación legal**: cómo se acredita y qué pasa si los apoderados discrepan.
7. **Autorización de imagen**: alcances, vigencia y procedimiento de revocación.
8. **Contratos de encargo** con Neon, Cloudflare y el web service.
9. **Procedimiento de brechas** y quién comunica a las familias.
10. **Dictamen sobre el art. 16 bis** antes de habilitar medicación en producción.

---

## 8. Calendario

| Cuándo | Qué |
| --- | --- |
| **Ahora** (Ley 19.628) | Consentimiento y aviso para salud/PIE/judicial; procedimiento de derechos; dejar de enviar contraseñas; rotar credenciales; reiniciar la base de trabajo |
| **Antes de la matrícula 2027** | Tabla de retención; contratos de encargo; representación legal del firmante; revisión del diseño de medicación |
| **Antes del 15-10-2027** | Procedimiento de brechas; evaluación de impacto; registro de actividades de tratamiento; análisis de transferencia internacional; revisión de contratos y del art. 16 bis |
| **Permanente** | Aviso vigente, consentimientos versionados, auditoría revisada, respaldo con restauración probada |

**Advertencia sobre la fecha.** La Ley 21.855 postergó la vigencia, no las
obligaciones. Ordenar datos de un colegio toma meses; empezar en 2027 es empezar
tarde.

---

## 9. Riesgos y consecuencias

| Riesgo | Consecuencia |
| --- | --- |
| Datos de salud de menores sin base de licitud | Infracción grave (art. 34 ter g) una vez vigente la Ley 21.719; hoy, tratamiento contra el art. 10 de la Ley 19.628 |
| Tratar a sabiendas datos de NNA contra la ley | Infracción gravísima (art. 34 quáter e) |
| Multas | Hasta 5.000 UTM (leve), 10.000 (grave) y 20.000 (gravísima), con hasta el triple por reincidencia |
| Brecha con datos sensibles o de menores de 14 | Notificación a la Agencia y comunicación individual a las familias |
| Daño a los titulares | Responsabilidad civil (art. 23 Ley 19.628) y riesgo reputacional para el sostenedor |
| Ficha firmada con texto «pendiente de aprobación» | Consentimiento cuestionable y documento institucional débil |

---

## 10. Fuentes

- Ley 21.719, texto en la Biblioteca del Congreso Nacional:
  https://www.bcn.cl/leychile/Navegar?idNorma=1209272
- Ley 21.855 (posterga la vigencia al 15-10-2027 y amplía el Consejo Directivo),
  publicada en el Diario Oficial el 23-11-2026:
  https://www.bcn.cl/leychile/navegar?idNorma=1230520
- Ley 19.628 vigente:
  https://www.bcn.cl/leychile/Navegar?idNorma=141599
- Ley 20.584, arts. 12 y 13 (SUSESO):
  https://www.suseso.gob.cl/612/w3-propertyvalue-130626.html
- Ley 20.584, art. 13 (conservación y acceso):
  https://www.suseso.gob.cl/612/w3-propertyvalue-130630.html
- Ley 21.430 sobre garantías de la niñez (referencia general)

---

*Este documento describe el estado del sistema al 29-11-2026 y las obligaciones
que le son aplicables. No reemplaza el dictamen del sostenedor ni la revisión de
un abogado; los puntos del §7 requieren decisión y firma institucional.*
