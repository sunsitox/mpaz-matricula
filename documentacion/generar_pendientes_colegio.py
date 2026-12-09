#!/usr/bin/env python3
# Genera documentacion/pendientes-colegio.tex a partir de /tmp/tipeos.txt
# (lista "ROL | RUN" de 120 RUNs con DV malo) y compila con pdflatex.
"""Generador del documento de pendientes con el colegio (MPAZ)."""

import pathlib
import sys

BASE = pathlib.Path(__file__).resolve().parent
TIPEOS = pathlib.Path(sys.argv[1]) if len(sys.argv) > 1 else pathlib.Path("/tmp/tipeos.txt")
SALIDA = BASE / "pendientes-colegio.tex"

RESTRICCIONES = [
    ("100769212-5", "DALLEY JULIANA MELO CANO", "padre"),
    ("24465266-2", "ISIORA BELEN MAZUELA PAREDES", "padre"),
    ("24550695-3", "IGNACIA MAKARENA FRIAS PLAZA", "padre"),
    ("24554498-7", "EMILIA ANAIS IBARRA CORVALAN", "padre"),
    ("24666159-6", "JOSEFINA IGNACIA ALVAREZ MANZANO", "padre"),
    ("24732806-8", "MELEK GANZEL VELEZ JORGES", "padre"),
    ("24777917-5", "MONSERRAT ESPERANZA SEPULVEDA SILVA", "madre"),
    ("26066894-6", "LUIS ALFONZO CABRERA CABRERA", "padre"),
    ("27226702-2", "SAHIR MAXIMILIANO RUBIO ESPINOZA", "madre"),
    ("28489341-7", "LOUNEDY ANAIKA GUADYS", "madre"),
]


def latex(s: str) -> str:
    return (s.replace("\\", "\\textbackslash{}").replace("&", "\\&").replace("%", "\\%")
             .replace("$", "\\$").replace("#", "\\#").replace("_", "\\_")
             .replace("{", "\\{").replace("}", "\\}").replace("~", "\\textasciitilde{}")
             .replace("^", "\\textasciicircum{}"))


def main() -> None:
    filas = []
    for linea in TIPEOS.read_text(encoding="utf-8").splitlines():
        linea = linea.strip()
        if not linea:
            continue
        rol, _, run = linea.partition("|")
        filas.append((rol.strip(), run.strip()))
    filas.sort(key=lambda r: (r[1], r[0]))

    anexo_tipeos = "\n".join(f"    {latex(rol)} & \\texttt{{{latex(run)}}} \\\\" for rol, run in filas)
    anexo_rest = "\n".join(
        f"    \\texttt{{{latex(run)}}} & {latex(nombre)} & {latex(quien)} \\\\"
        for run, nombre, quien in RESTRICCIONES
    )

    tex = r"""\documentclass[11pt,a4paper]{article}
\usepackage[spanish,es-tabla]{babel}
\usepackage[utf8]{inputenc}
\usepackage[T1]{fontenc}
\usepackage{lmodern}
\usepackage{microtype}
\usepackage{geometry}
\usepackage{array}
\usepackage{longtable}
\usepackage{booktabs}
\usepackage{enumitem}
\usepackage{fancyhdr}
\usepackage{xcolor}
\usepackage{amssymb}
\usepackage{hyperref}
\geometry{margin=2.2cm}

\definecolor{mpazAzul}{HTML}{0F2537}
\definecolor{mpazDorado}{HTML}{F59E0B}
\definecolor{mpazGris}{HTML}{5C6470}

\hypersetup{colorlinks=true,linkcolor=mpazAzul,urlcolor=mpazAzul,
  pdftitle={Portal de Matrícula MPAZ — Pendientes con el colegio},
  pdfauthor={Escuela Escritora Marcela Paz}}

\pagestyle{fancy}
\fancyhf{}
\fancyhead[L]{\small\color{mpazGris}MPAZ · Portal de Matrícula}
\fancyhead[R]{\small\color{mpazGris}Pendientes con el colegio}
\fancyfoot[C]{\small\color{mpazGris}\thepage}
\renewcommand{\headrulewidth}{0.7pt}
\setlist[itemize]{leftmargin=1.1em,itemsep=0.35em}

\begin{document}

\begin{center}
{\Large\bfseries\color{mpazAzul}Portal de Matrícula MPAZ}\\[0.4em]
{\large Lo pendiente con el colegio}\\[0.6em]
{\small Escuela Escritora Marcela Paz · 3 de diciembre de 2026}
\end{center}

El sistema ya carga, valida e imputa los datos que vienen correctos en la
fuente (vínculos, apoderados, salud, cursos e identificadores extranjeros).
Lo que sigue es \textbf{todo lo que sólo el colegio puede decidir, aprobar
o corregir} antes de operar en producción. Cada punto trae casilla para
marcarlo en la reunión.

\section*{1. Decisiones y aprobaciones}
\begin{itemize}[label=$\square$]
  \item Textos de las autorizaciones de imagen (por canal) y de convivencia,
    aprobados por Dirección, Convivencia y el sostenedor.
  \item Protocolo escrito de medicación por TENS: custodia de medicamentos y
    qué hacer si el TENS no está (cuestionario de 12 preguntas ya entregado).
  \item Matriz final de permisos por rol (qué ve y qué edita cada perfil).
  \item Formato único de ficha para matrícula nueva y renovación, con anexos.
  \item Si un dato cambia tras la firma: ¿se vuelve a firmar siempre o sólo
    en cambios importantes?
  \item Alcance de lo visible por perfil (¿PIE y Convivencia ven salud y
    judicial? ¿UTP, Dirección e Inspectoría ven esos antecedentes?).
  \item Alcance del registro público (preinscripción del apoderado o captura
    asistida; qué crea, validaciones y quién revisa).
  \item Revisión jurídica y del sostenedor antes de operar (consentimientos,
    tratamiento de datos, protocolos de salud).
  \item Cumplimiento de la Ley 21.719, vigente el 15-10-2027 (aviso de
    privacidad y derechos).
  \item Firma de la tabla de conservación de datos (decisiones 14 y 15).
  \item Alcance de la carga inicial: ¿sólo estudiante y familia, o también
    curso y matrícula?
  \item Quién corrige la lista de cuarentena y en qué plazo.
  \item Fuente de verdad: ¿el Excel manda y el Access sólo se consulta?
  \item Reemplazar las 9 cuentas de prueba por las reales y definir quién
    conserva la administración.
  \item Membrete del certificado: dato identificatorio del colegio más
    visible; campos definitivos de la ficha médica del personal.
  \item Situación familiar: ¿con o sin documentos adjuntos?
\end{itemize}

\section*{2. Datos que debe corregir o entregar el colegio}
\begin{itemize}[label=$\square$]
  \item \textbf{120 RUNs con dígito verificador malo} (Anexo A): cotejar con
    la cédula y corregir en la fuente. Con el RUT corregido, la próxima
    carga los ingresa sola. Incluye los casos de las 9 fichas que siguen sin
    vínculo y de las 23 sin apoderado principal.
  \item \textbf{10 restricciones judiciales/familiares sin documento}
    (Anexo B): revisar caso a caso; no se cargan sin el respaldo.
  \item \textbf{Curso de SOFIA ALEJANDRA PUSHAINA} (100.624.672-5,
    matrícula 2027): la fuente no lo trae.
  \item \textbf{Retiro sin RUT}: 36 alumnos traen nombre de quien retira
    pero sin identificador (más los transportes escolares sin vínculo) y 29
    no traen ningún dato. Informar el RUT o confirmar el transporte.
  \item \textbf{4 alumnos sin teléfono de emergencia} en la fuente: sin
    teléfono no se puede guardar el contacto.
\end{itemize}

\section*{3. Recepción}
\begin{center}
\begin{tabular}{p{7cm}p{7cm}}
  \hrulefill & \hrulefill \\
  Nombre y firma (Dirección) & Nombre y firma (Sostenedor) \\[1.2em]
  \hrulefill & \hrulefill \\
  Fecha & Observaciones \\
\end{tabular}
\end{center}

\clearpage
\section*{Anexo A — RUNs con dígito verificador malo (120)}
\begin{longtable}{ll}
\toprule
Rol & RUN \\
\midrule
\endhead
\bottomrule
\endfoot
""" + anexo_tipeos + r"""
\end{longtable}

\section*{Anexo B — Restricciones por revisar (10)}
\begin{longtable}{lll}
\toprule
RUN estudiante & Nombre & Restricción declarada \\
\midrule
\endhead
\bottomrule
\endfoot
""" + anexo_rest + r"""
\end{longtable}

\end{document}
"""
    SALIDA.write_text(tex, encoding="utf-8")
    print(f"Escrito {SALIDA} ({len(filas)} RUNs).")


if __name__ == "__main__":
    main()
