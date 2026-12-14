# Documentación — Portal de Matrícula MPAZ

Escuela Básica «Escritora Marcela Paz». Esta carpeta reúne todo lo escrito
sobre el portal: los documentos que se entregan al colegio, los del proyecto y
los de puesta en marcha.

Los documentos largos están divididos en bloques (`bloques/`) para revisarlos
de a poco. Todos comparten la misma tipografía, los mismos colores y el mismo
estilo de títulos, que viven en `comun/`.

## Documentos que se entregan al colegio

| Carpeta | Documento | Para qué sirve |
|---|---|---|
| `modulo-matricula/` | Documentación técnica (40 páginas) | Cómo está construido el portal: arquitectura, base de datos, roles, flujos, seguridad y pruebas. |
| `manual-usuarios/` | Manual de uso (32 páginas) | Cómo trabaja cada rol, paso por paso, con capturas. |
| `base-de-datos/` | Documentación de la base (43 páginas) | Cada tabla, vista y función del esquema `mpaz_matricula`. |

En la raíz de esta carpeta hay dos documentos de reunión:

- `presentacion-colegio.md`: estado por módulo, decisiones que faltan y datos que
  debe entregar el colegio. Es el documento de la reunión con Dirección.
- `pendientes-colegio.tex` y `.pdf` (6 páginas): la lista de pendientes en
  formato imprimible. Se genera con `generar_pendientes_colegio.py`.

## `proyecto/` — Documentos del proyecto

Describen el sistema o el trato con el colegio.

- `SRS_Escuela_Marcela_Paz.md` y `Documento 1 — SRS … .docx`: especificación de
  requisitos. Borrador histórico del 15-10-2026; el alcance vigente está en la
  documentación técnica.
- `roles-permisos-actuales.md`: matriz de permisos vigente, rol por rol.
- `revision-legal-portal-mpaz.md`: marco legal completo, con 14 hallazgos.
- `revision-ley-21719.md`: detalle de la Ley 21.719.
- `politica-retencion-datos.md`: reglas R1 a R12 de conservación y borrado.
- `decisiones-pendientes-colegio.md`: lo que falta que decida el colegio.
- `checklist-portal-matricula-modulo-3.md`: avance por requisito, MAT-01 a MAT-19.
- `design-system.md`: colores, tipografía, componentes y estados visuales.
- `diagrama-relacional.md`: borrador del modelo de datos.
- `plan-limpieza-y-recarga-2027.md`: limpieza y recarga de alumnos. Planificado.
- `plan-pruebas-portal-mpaz.xlsx` y `generar_plan_pruebas.py`: plan de pruebas y
  el script que lo genera.
- `protocolo-medicacion-preguntas-TENS-direccion.docx`: protocolo de medicación
  aprobado el 10-12-2026.
- `fuente-escuela/`: requerimientos y ficha 2026 que entregó el colegio, más los
  logos de la marca.

## `operacion/` — Puesta en marcha

- `deployment.md`: distribución, software, Cloudflare y respaldos.
- `migracion-servidor-runbook.md`: pasos de la migración al servidor.
- `ficha-servidor-mpaz-server.md`: hardware y estado de `mpaz-server`.
- `migracion-base-local-preparacion.md`: paso de Neon a PostgreSQL local.
- `respuesta-ti-cloudflare.md`: respuestas al equipo TI del colegio.

## `comun/` — Estilo compartido

- `comun/estilo-mpaz.tex`: tipografía, colores, encabezados, portada y cajas de
  nota. Los cuatro documentos lo cargan con `\input{../comun/estilo-mpaz}`, así
  que un cambio de estilo se hace una vez.
- `comun/logo-mpaz-con-lema.png`: el logo de la portada. Vive aquí para que cada
  documento se compile sin depender de carpetas del código.

## Cómo se compila un PDF

Cada documento es un `.tex` con un `bloques/` al lado. Compile dos veces desde
la carpeta del documento:

```bash
cd documentacion/modulo-matricula
pdflatex documentacion-tecnica.tex
pdflatex documentacion-tecnica.tex
```

Los bloques `base-de-datos/bloques/02-tablas.tex` y `03-programacion.tex` son
generados por `base-de-datos/generar.py`: no se editan a mano. El script lee el
catálogo de PostgreSQL y los reescribe.

`modulo-matricula/documentacion-tecnica.md` es la fuente de la arquitectura y de
los diagramas. Los diagramas se extraen con
`modulo-matricula/extraer_diagramas.py` y quedan en `modulo-matricula/diagramas/`.

## Reglas de esta carpeta

- Los archivos de compilación (`.aux`, `.log`, `.out`, `.toc`, `.lof`, `.lot`)
  no se versionan. Están en `.gitignore`.
- Las capturas del manual usan datos de ejemplo, no de alumnos reales.
- `modulo-matricula/_herramientas/` (mermaid-cli) es local y tampoco se versiona:
  se recrea con `npm install`.
