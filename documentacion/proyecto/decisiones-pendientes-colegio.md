# Decisiones pendientes del colegio · Portal de Matrícula MPAZ

**19-11-2026 · Documento de trabajo (actualizado 26-11-2026).** Contiene *sólo* lo que
queda pendiente o inconcluso. Todo lo ya resuelto —UTP y Convivencia como
perfiles separados; firmante del certificado (subrogante, cargo «Director»);
documentos obligatorios retirados del alcance (26-11-2026); conservación con plazos
propios (dec. 14 y 15: constancia académica permanente, expediente 5 años tras el egreso,
auditoría y alertas 12 meses); observaciones
de situación familiar (área `SITUACION_FAMILIAR`, dec. 19 por defecto); notas
de retiro (UTP y Convivencia escriben, Secretaría e Inspectoría leen);
Pre-kínder/Kínder sin letra— quedó aplicado en desarrollo y **no se repite
aquí**. Lo que sigue abajo es lo que falta confirmar o entregar.

**Aprobado el 10-12-2026:** los textos de las autorizaciones de imagen y convivencia y el protocolo de medicación por TENS (conversado con el TENS). Salen de la lista.

**Confirmado por el colegio el 26-11-2026 y ya fuera de la lista:** la matrícula la
crea y formaliza **Secretaría** (leer, crear, editar, exportar); Dirección lee,
valida y exporta; Inspectoría lee y edita; PIE lee; UTP lee y exporta; Convivencia,
TENS y Docente leen. La autorización de paracetamol vive en la ficha de matrícula y
la responde el apoderado. El formato del certificado de alumno regular está aprobado.
Los documentos obligatorios se retiran del alcance (se definen caso a caso) y la
conservación de datos ya tiene plazos propuestos (dec. 14 y 15, `documentacion/proyecto/revision-ley-21719.md` §4),
pendientes de firma del sostenedor.

| # | Qué falta | Propuesta por defecto (aplicada en desarrollo) | Pendiente del colegio |
| --- | --- | --- | --- |
| 1 | **Matriz de permisos en la base del colegio** | Matriz vigente aprobada como base (ver `documentacion/proyecto/roles-permisos-actuales.md`); seguirá ajustándose por implementaciones aún no aplicadas del todo | Cargarla en la base del colegio, con respaldo previo. Sin ella, las pantallas responden 403 tras el login. |
| 2 | ~~**Protocolo de medicación por TENS** (MAT-05)~~ | **Aprobado el 10-12-2026**, conversado con el TENS. Medicación habilitada desde el 25-11-2026 (`Medicacion:Habilitada=true`). | — |
| 3 | ~~**Textos legales de autorizaciones** de imagen y convivencia (dec. 4)~~ | **Aprobados el 10-12-2026** por Dirección, Convivencia Escolar y el sostenedor. Los textos del repositorio se mantienen. | — |
| 5 | **Observaciones de situación familiar** (dec. 19, en detalle) | Área propia `SITUACION_FAMILIAR`; UTP y Convivencia leen/crean/editan, Dirección lee; sin adjuntos | Decidir si llevarán adjuntos (`documento_id`) y quién los autoriza. |
| 6 | **Ficha médica del personal de 7 secciones** | Ficha médica general implementada en el apartado *Personal* (UTP + Dirección) | Entregar los campos por sección de la ficha oficial; al recibirla se implementa. |
| 7 | **Cumplimiento legal** (hoy Ley 19.628; Ley 21.719 desde el 15-10-2027 por la Ley 21.855) | Revisión completa en `documentacion/proyecto/revision-legal-portal-mpaz.md` (14 hallazgos): base de licitud por categoría, consentimiento de salud/PIE/judicial, aviso, derechos, retención y contratos con Neon/Cloudflare | Aprobar la base de licitud de cada dato, el texto de aviso y consentimiento, la tabla de retención (ya vigente en `documentacion/proyecto/politica-retencion-datos.md`, sobre §4 de `documentacion/proyecto/revision-ley-21719.md`, dec. 14 y 15) y el alcance de la ficha médica escolar. Dictamen sobre el art. 16 bis antes de habilitar medicación. La conservación indefinida es una decisión del sostenedor, no una obligación legal. |
| 8 | **Membrete del certificado de alumno regular** | Folio, código de validación pública y 30 días; firmante subrogante con cargo «Director» | El formato está aprobado (26-11-2026). Falta precisar el dato identificatorio del colegio que debe aparecer y hacerlo más visible. |
| 9 | **Constancia de egreso de 8º básico** | PDF emitido con folio `CEG-año-id` y marca visible «Texto y firma provisionales» mientras falte la definición | Texto y firma oficiales, si lleva código de verificación en línea como el certificado de alumno regular, y quién puede emitirla (hoy `EGRESO:CREAR`). |
| 10 | **Permiso del egreso para Dirección** | Dirección lee el egreso; Secretaría e Inspectoría lo registran, corrigen y anulan (`EGRESO:LEER/CREAR/EDITAR`) | Decidir si Dirección también registra, corrige y anula el egreso. |
| 11 | **Reporte de egresados por año** | Pantalla `/Reportes/Egresados` con descarga CSV, mismo permiso `EGRESO:LEER` para ver y descargar; no lista egresos anulados | Decidir si la descarga exige un permiso aparte (`EXPORTAR`, como los otros reportes) y si los anulados se listan como historial aparte. |
