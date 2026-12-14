#!/usr/bin/env python3
"""Genera la documentación de tablas del esquema mpaz_matricula.

Lee el catálogo de PostgreSQL (la base local de desarrollo, puerto 5433) y
escribe dos bloques LaTeX: bloques/02-tablas.tex y bloques/03-programacion.tex.
La parte escrita a mano vive en bloques/01-general.tex.

Uso:
    PGPASSWORD=... python generar.py [nombre_base]

La cadena se toma de PGHOST / PGPORT / PGUSER / PGDATABASE y la clave de
PGPASSWORD, igual que psql. No guarda credenciales.
"""
import os
import subprocess
import sys

ESQUEMA = "mpaz_matricula"
BASE = sys.argv[1] if len(sys.argv) > 1 else os.environ.get("PGDATABASE", "mpaz_matricula")
AQUI = os.path.dirname(os.path.abspath(__file__))

GRUPOS = [
    ("Seguridad y acceso", [
        "funcionario", "funcionario_rol", "rol", "rol_permiso",
        "historial_cambios", "registros_acceso",
        'AspNetUsers', 'AspNetRoles', 'AspNetUserRoles', 'AspNetRoleClaims',
        'AspNetUserClaims', 'AspNetUserLogins', 'AspNetUserTokens',
        '__EFMigrationsHistory',
    ]),
    ("Estudiantes, personas y familia", [
        "estudiante", "persona", "estudiante_persona", "comuna",
        "contacto_emergencia", "retiro_autorizado", "restriccion_familiar",
    ]),
    ("Matrícula, ficha y año escolar", [
        "anio_escolar", "curso", "matricula_anual", "ficha_version", "folio_secuencia",
    ]),
    ("Expediente, autorizaciones y documentos", [
        "documento", "requisito_documental", "plantilla_autorizacion",
        "autorizacion", "autorizacion_alcance", "certificado_emitido",
        "egreso_estudiante", "constancia_egreso", "nota_retiro",
        "observacion_situacion_familiar", "alerta_revision",
    ]),
    ("Salud, PIE y medicación", [
        "antecedente_salud", "situacion_medica", "antecedente_apoyo",
        "ficha_medica_funcionario", "ficha_salud_funcionario",
        "prescripcion", "administracion_medicamento", "atencion_tens",
    ]),
]


def consultar(sql):
    """Devuelve las filas como listas de texto (separador |, sin cabecera)."""
    entorno = dict(os.environ)
    salida = subprocess.run(
        ["psql", "-A", "-t", "-F", "\x1f", "-v", "ON_ERROR_STOP=1", "-c", sql],
        capture_output=True, text=True, encoding="utf-8", env=entorno,
    )
    if salida.returncode != 0:
        raise SystemExit("psql falló: " + salida.stderr.strip())
    return [linea.split("\x1f") for linea in salida.stdout.splitlines() if linea]


def plano(sql):
    """Ejecuta la consulta con los saltos de línea aplanados."""
    return consultar(sql)


def esc(texto):
    """Escapa lo que LaTeX rompe."""
    if texto is None:
        return ""
    reemplazos = {
        "\\": r"\textbackslash{}", "&": r"\&", "%": r"\%", "$": r"\$",
        "#": r"\#", "_": r"\_", "{": r"\{", "}": r"\}",
        "~": r"\textasciitilde{}", "^": r"\textasciicircum{}",
        '"': r"\textquotedbl{}",
    }
    return "".join(reemplazos.get(c, c) for c in texto)


def cod(texto):
    return r"\codigo{" + esc(texto) + "}"


def cod_largo(texto):
    """Código que puede partirse: permite un corte después de cada guion bajo.

    Sin esto, las definiciones de índices y disparadores se salen del margen y
    el texto se corta en el PDF.
    """
    escapado = esc(texto).replace(r"\_", r"\_\allowbreak{}")
    # Puntos de corte en los separadores de una definición SQL: sin ellos, una
    # regla o un índice largo se sale del margen y se corta en el PDF.
    for marca in ("::", "(", ")", ","):
        escapado = escapado.replace(marca, marca + r"\allowbreak{}")
    return r"\codigo{" + escapado + "}"


def tablas():
    filas = consultar(f"""
        SELECT c.relname, regexp_replace(coalesce(obj_description(c.oid, 'pg_class'), ''), '[\\n\\r]+', ' ', 'g')
        FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace
        WHERE n.nspname = '{ESQUEMA}' AND c.relkind IN ('r', 'p')
        ORDER BY c.relname""")
    return [(f[0], f[1]) for f in filas]


def columnas():
    filas = consultar(f"""
        SELECT c.relname, a.attname, format_type(a.atttypid, a.atttypmod),
               a.attnotnull, coalesce(pg_get_expr(d.adbin, d.adrelid), ''),
               regexp_replace(coalesce(col_description(c.oid, a.attnum), ''), '[\\n\\r]+', ' ', 'g')
        FROM pg_class c
        JOIN pg_namespace n ON n.oid = c.relnamespace
        JOIN pg_attribute a ON a.attrelid = c.oid AND a.attnum > 0 AND NOT a.attisdropped
        LEFT JOIN pg_attrdef d ON d.adrelid = c.oid AND d.adnum = a.attnum
        WHERE n.nspname = '{ESQUEMA}' AND c.relkind IN ('r', 'p')
        ORDER BY c.relname, a.attnum""")
    return filas


def restricciones():
    filas = consultar(f"""
        SELECT c.relname, k.conname, k.contype,
               regexp_replace(pg_get_constraintdef(k.oid), '[\\n\\r]+', ' ', 'g')
        FROM pg_constraint k
        JOIN pg_class c ON c.oid = k.conrelid
        JOIN pg_namespace n ON n.oid = c.relnamespace
        WHERE n.nspname = '{ESQUEMA}'
        ORDER BY c.relname, k.contype, k.conname""")
    return filas


def indices():
    filas = consultar(f"""
        SELECT c.relname, i.relname, pg_get_indexdef(x.indexrelid)
        FROM pg_index x
        JOIN pg_class c ON c.oid = x.indrelid
        JOIN pg_class i ON i.oid = x.indexrelid
        JOIN pg_namespace n ON n.oid = c.relnamespace
        WHERE n.nspname = '{ESQUEMA}'
          AND NOT EXISTS (SELECT 1 FROM pg_constraint k WHERE k.conindid = x.indexrelid)
        ORDER BY c.relname, i.relname""")
    return filas


def triggers():
    filas = consultar(f"""
        SELECT c.relname, t.tgname, pg_get_triggerdef(t.oid)
        FROM pg_trigger t
        JOIN pg_class c ON c.oid = t.tgrelid
        JOIN pg_namespace n ON n.oid = c.relnamespace
        WHERE n.nspname = '{ESQUEMA}' AND NOT t.tgisinternal
        ORDER BY c.relname, t.tgname""")
    return filas


def funciones():
    filas = consultar(f"""
        SELECT p.proname, pg_get_function_identity_arguments(p.oid),
               pg_get_function_result(p.oid), p.prokind,
               coalesce(obj_description(p.oid, 'pg_proc'), '')
        FROM pg_proc p
        JOIN pg_namespace n ON n.oid = p.pronamespace
        WHERE n.nspname = '{ESQUEMA}'
          AND NOT EXISTS (SELECT 1 FROM pg_depend d
                          WHERE d.objid = p.oid AND d.deptype = 'e')
        ORDER BY p.prokind, p.proname""")
    return filas


def vistas():
    """Las vistas se piden una por una: su definición ocupa varias líneas."""
    nombres = consultar(f"""
        SELECT c.relname
        FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace
        WHERE n.nspname = '{ESQUEMA}' AND c.relkind = 'v'
        ORDER BY c.relname""")
    vistas_leidas = []
    for (nombre,) in nombres:
        salida = subprocess.run(
            ["psql", "-A", "-t", "-v", "ON_ERROR_STOP=1", "-c",
             f"SELECT pg_get_viewdef('{ESQUEMA}.{nombre}'::regclass, true)"],
            capture_output=True, text=True, encoding="utf-8", env=dict(os.environ))
        if salida.returncode != 0:
            raise SystemExit("psql falló: " + salida.stderr.strip())
        vistas_leidas.append((nombre, salida.stdout.strip()))
    return vistas_leidas


def secuencias():
    return consultar(f"SELECT count(*) FROM pg_class c JOIN pg_namespace n "
                     f"ON n.oid = c.relnamespace WHERE n.nspname = '{ESQUEMA}' "
                     f"AND c.relkind = 'S'")[0][0]


def bloque_tablas(lista_tablas, cols, cons, idx, trg):
    por_tabla = {}
    for tabla, nombre, tipo, obligatorio, omision, comentario in cols:
        por_tabla.setdefault(tabla, []).append((nombre, tipo, obligatorio, omision, comentario))

    restricciones = {}
    for tabla, nombre, tipo, definicion in cons:
        restricciones.setdefault(tabla, []).append((nombre, tipo, definicion))

    indices_por = {}
    for tabla, nombre, definicion in idx:
        indices_por.setdefault(tabla, []).append((nombre, definicion))

    triggers_por = {}
    for tabla, nombre, definicion in trg:
        triggers_por.setdefault(tabla, []).append((nombre, definicion))

    lineas = [
        "% Generado por generar.py — no editar a mano.",
        r"\section{Tablas}",
        "",
        "Cada tabla indica sus columnas, sus restricciones, sus índices y sus "
        "disparadores de auditoría. Los nombres largos se cortan con guion bajo.",
        "",
    ]

    nombres = [t[0] for t in lista_tablas]
    comentarios = dict(lista_tablas)

    def emitir(nombre):
        lineas.append(r"\subsection{" + esc(nombre) + "}")
        comentario = comentarios.get(nombre, "")
        if comentario:
            lineas.append("")
            lineas.append(esc(comentario))
        lineas.append("")
        lineas.append(r"\begingroup\footnotesize")
        lineas.append(r"\begin{longtable}{@{}p{0.26\textwidth}p{0.24\textwidth}p{0.07\textwidth}p{0.33\textwidth}@{}}")
        lineas.append(r"\toprule")
        lineas.append(r"\textbf{Columna} & \textbf{Tipo} & \textbf{Oblig.} & \textbf{Por omisión / comentario}\\")
        lineas.append(r"\midrule")
        for col, tipo, obligatorio, omision, comentario_col in por_tabla.get(nombre, []):
            detalle = []
            if omision:
                detalle.append("por omisión " + cod_largo(omision))
            if comentario_col:
                detalle.append(esc(comentario_col))
            lineas.append(
                f"{esc(col)} & {esc(tipo)} & {'sí' if obligatorio == 't' else 'no'} & "
                f"{' · '.join(detalle)}\\\\")
        lineas.append(r"\bottomrule")
        lineas.append(r"\end{longtable}")

        propias = [c for c in restricciones.get(nombre, []) if c[1] in ("p", "f", "u", "c", "x", "e")]
        if propias:
            lineas.append(r"\begin{itemize}[leftmargin=*,itemsep=0.15em]")
            for con_nombre, tipo, definicion in propias:
                etiqueta = {"p": "Clave primaria", "f": "Llave foránea", "u": "Único",
                            "c": "Regla", "x": "Exclusión", "e": "Regla"}[tipo]
                lineas.append(f"\\item \\textbf{{{etiqueta}}}: {cod_largo(definicion)}")
            lineas.append(r"\end{itemize}")

        if indices_por.get(nombre):
            lineas.append(r"\begin{itemize}[leftmargin=*,itemsep=0.15em]")
            for nombre_indice, definicion in indices_por[nombre]:
                lineas.append(f"\\item \\textbf{{Índice}} {esc(nombre_indice)}: {cod_largo(definicion)}")
            lineas.append(r"\end{itemize}")

        if triggers_por.get(nombre):
            lineas.append(r"\begin{itemize}[leftmargin=*,itemsep=0.15em]")
            for nombre_trigger, definicion in triggers_por[nombre]:
                lineas.append(f"\\item \\textbf{{Disparador}} {esc(nombre_trigger)}: {cod_largo(definicion)}")
            lineas.append(r"\end{itemize}")

        lineas.append(r"\endgroup")
        lineas.append("")

    ya = set()
    for grupo, miembros in GRUPOS:
        lineas.append(r"\subsection*{" + esc(grupo) + "}")
        lineas.append(r"\addcontentsline{toc}{subsection}{" + esc(grupo) + "}")
        for nombre in miembros:
            if nombre in nombres:
                emitir(nombre)
                ya.add(nombre)

    otros = [n for n in nombres if n not in ya]
    if otros:
        lineas.append(r"\subsection*{Otras tablas}")
        lineas.append(r"\addcontentsline{toc}{subsection}{Otras tablas}")
        for nombre in otros:
            emitir(nombre)

    return "\n".join(lineas) + "\n"


def bloque_programacion(funcs, trg, vis, n_secuencias):
    lineas = [
        "% Generado por generar.py — no editar a mano.",
        r"\section{Funciones, disparadores, vistas y secuencias}",
        "",
    ]

    lineas.append(r"\subsection{Funciones}")
    lineas.append("")
    # en footnotesize y con las nombres partibles: uno de 35 caracteres no
    # cabe en la columna y se salía de la hoja.
    lineas.append(r"\begingroup\footnotesize")
    lineas.append(r"\begin{longtable}{@{}>{\raggedright\arraybackslash}p{0.30\textwidth}>{\raggedright\arraybackslash}p{0.32\textwidth}>{\raggedright\arraybackslash}p{0.28\textwidth}@{}}")
    lineas.append(r"\toprule")
    lineas.append(r"\textbf{Función} & \textbf{Argumentos} & \textbf{Devuelve}\\")
    lineas.append(r"\midrule")
    comentarios = []
    for nombre, argumentos, resultado, tipo, comentario in funcs:
        lineas.append(f"{cod_largo(nombre)} & {esc(argumentos) or '—'} & {esc(resultado)}\\\\")
        if comentario:
            comentarios.append((nombre, comentario))
    lineas.append(r"\bottomrule")
    lineas.append(r"\end{longtable}")
    lineas.append(r"\endgroup")
    lineas.append("")

    if comentarios:
        lineas.append("Funciones con descripción propia:")
        lineas.append(r"\begin{itemize}[leftmargin=*,itemsep=0.15em]")
        for nombre, comentario in comentarios:
            lineas.append(f"\\item {cod(nombre)}: {esc(comentario)}")
        lineas.append(r"\end{itemize}")
        lineas.append("")

    lineas.append(r"\subsection{Disparadores}")
    lineas.append("")
    lineas.append(f"El esquema tiene {len(trg)} disparadores. En Neon son 49 hasta que "
                  "se aplique el paso 44, que agrega los tres de la configuración.")
    lineas.append("")
    lineas.append(r"\begingroup\footnotesize")
    lineas.append(r"\begin{longtable}{@{}>{\raggedright\arraybackslash}p{0.21\textwidth}>{\raggedright\arraybackslash}p{0.25\textwidth}p{0.45\textwidth}@{}}")
    lineas.append(r"\toprule")
    lineas.append(r"\textbf{Tabla} & \textbf{Disparador} & \textbf{Cuándo y qué ejecuta}\\")
    lineas.append(r"\midrule")
    for tabla, nombre, definicion in trg:
        # Los nombres se parten en cada guion bajo: uno de 43 caracteres no
        # cabe en la columna y se salía de la hoja.
        lineas.append(f"{cod_largo(tabla)} & {cod_largo(nombre)} & {cod_largo(definicion)}\\\\")
    lineas.append(r"\bottomrule")
    lineas.append(r"\end{longtable}")
    lineas.append(r"\endgroup")
    lineas.append("")

    lineas.append(r"\subsection{Vistas}")
    lineas.append("")
    for nombre, definicion in vis:
        lineas.append(r"\subsubsection{" + esc(nombre) + "}")
        lineas.append("")
        # breaklines y breakanywhere: el SQL de una vista ocupa una línea muy
        # larga y, sin esto, se sale de la hoja y se pierde el final.
        lineas.append(r"\begin{lstlisting}")
        for renglon in definicion.strip().splitlines():
            lineas.append(renglon.rstrip())
        lineas.append(r"\end{lstlisting}")
        lineas.append("")

    lineas.append(r"\subsection{Secuencias}")
    lineas.append("")
    lineas.append(f"El esquema tiene {n_secuencias} secuencias. La del folio de la ficha "
                  "la entrega la función " + cod("siguiente_folio") +
                  ", que reserva el número dentro de " + cod("folio_secuencia") + ".")
    lineas.append("")

    return "\n".join(lineas) + "\n"


def main():
    if not os.path.isdir(os.path.join(AQUI, "bloques")):
        os.makedirs(os.path.join(AQUI, "bloques"))

    datos_tablas = tablas()
    texto_tablas = bloque_tablas(datos_tablas, columnas(), restricciones(), indices(), triggers())
    with open(os.path.join(AQUI, "bloques", "02-tablas.tex"), "w", encoding="utf-8") as archivo:
        archivo.write(texto_tablas)

    texto_prog = bloque_programacion(funciones(), triggers(), vistas(), secuencias())
    with open(os.path.join(AQUI, "bloques", "03-programacion.tex"), "w", encoding="utf-8") as archivo:
        archivo.write(texto_prog)

    print(f"{len(datos_tablas)} tablas escritas en bloques/02-tablas.tex")


if __name__ == "__main__":
    main()
