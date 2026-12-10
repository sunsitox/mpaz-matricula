# Documentación — Portal de Matrícula MPAZ 2027

Dos documentos, cada uno en su carpeta y dividido en segmentos para revisar
de a poco sin abrir archivos largos.

## `modulo-matricula/` — Documentación técnica

Aquí vive todo lo técnico del sistema. El documento se llama **documentación
técnica**; la carpeta conserva el nombre del proyecto.

- `documentacion-tecnica.tex`: documento formal (preámbulo + `\input`).
  Compilar con `pdflatex documentacion-tecnica.tex` (2 pasadas); el resultado
  es `documentacion-tecnica.pdf`.
- `bloques/`: un archivo por bloque:
  `01-descripcion`, `02-arquitectura`, `03-base-de-datos`,
  `04-roles-y-permisos`, `05-flujos`, `06-seguridad`, `07-despliegue`,
  `08-pruebas-y-estado`, `09-pendientes`, `10-modulos-adicionales`
  (módulo Auth/SSO, módulo Asistencia, web service, estructura por módulos)
  y `11-avances-diciembre` (egreso, constancia, reportes, permisos, base
  local y rendimiento). Corte del documento: 10-12-2026.
- `documentacion-tecnica.md`: arquitectura 4+1 en Mermaid (escenarios, lógica,
  procesos, desarrollo y física), más modelo de datos, estados, seguridad,
  protección de datos (Ley 21.719) y operación. Es la fuente única de la
  arquitectura: el bloque `02-arquitectura` remite a él.
- `diagramas/`: los 15 diagramas renderizados en `.svg` (para PDF) y `.png`
  (para presentaciones); las fuentes Mermaid quedan en `diagramas/fuentes/`.
- `extraer_diagramas.py`: extrae los bloques del Markdown a `diagramas/fuentes/`.
- `_herramientas/`: `mermaid-cli` instalado sólo para esta carpeta. No se
  versiona: está en `.gitignore` y se recrea con `npm install`.

## `base-de-datos/` — Documentación de la base (10-12-2026)

Todo el esquema `mpaz_matricula`, objeto por objeto.

- `documentacion-base-datos.tex`: documento principal. Compilar con
  `pdflatex` (2 pasadas); el resultado es `documentacion-base-datos.pdf`
  (38 páginas).
- `bloques/01-general.tex`: escrito a mano (ambientes, esquemas,
  convenciones, permisos, retención y cómo regenerar).
- `bloques/02-tablas.tex` y `bloques/03-programacion.tex`: **generados**. No
  se editan a mano.
- `generar.py`: lee el catálogo de PostgreSQL (base local en el puerto 5433)
  y reescribe los dos bloques generados. Uso:
  `PGHOST=127.0.0.1 PGPORT=5433 PGUSER=postgres PGPASSWORD=... PGDATABASE=mpaz_matricula python generar.py`.

## `manual-usuarios/` — Manual de uso (10-12-2026)

- `manual-usuarios.tex`: documento principal (preámbulo + `\input`).
  Compilar con `pdflatex manual-usuarios.tex` (2 pasadas).
- `bloques/`: un archivo por segmento (actualizado el 10-12-2026 con el
  egreso, la constancia, la nueva firma tras corregir y los permisos de
  salud y judicial):
  `01-introduccion-acceso`, `02-panel`, `03-secretaria`,
  `04-direccion-inspectoria`, `05-roles-consulta` (PIE/UTP/Convivencia/
  Docente), `06-tens`, `07-admin-ti`,
  `08-certificados-reportes-alertas`, `09-faq-glosario-soporte`.
- `capturas/`: 28 capturas del portal en funcionamiento, con nombres y RUN de
  ejemplo (Ley 19.628 y 21.719). Las 21 generales se regeneran con
  `mpaz-matricula/pruebas-visuales/capturar-manual.mjs`; las 7 del egreso
  (bloque, egreso registrado, constancia, reporte, casilla de nueva firma,
  ficha de Inspectoría sin salud y CSV descargado) con
  `capturar-egreso.mjs`. Ambas usan el portal levantado en
  `http://localhost:5199`.

## `cierre-portal-matricula` — Acta de cierre (3-12-2026)

Documento para la reunión con el colegio: qué se verificó y con qué evidencia,
las 10 decisiones por responder (con espacio para escribir la respuesta), los
documentos que debe entregar el colegio, el trabajo pendiente con criterio de
aceptación, la puesta en marcha y las firmas.

- `cierre-portal-matricula.md`: versión para llevar y anotar (checklists y tablas
  en blanco).
- `cierre-portal-matricula.tex` + `.pdf`: misma acta en formato imprimible con la
  paleta institucional. Se compila con `pdflatex cierre-portal-matricula.tex`
  (2 pasadas) desde esta carpeta.

## `presentacion-colegio.md`

Documento de presentación para Dirección: estado por módulo, decisiones
pendientes y datos que debe entregar el colegio.

Supuestos a confirmar con el colegio: matriz final, protocolo TENS, textos
legales y Ley 21.719, quién formaliza, registro público, borrado de `mpaz_web`.
