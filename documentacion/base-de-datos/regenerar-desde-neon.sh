#!/usr/bin/env bash
# Reconstruye la documentación de base de datos desde Neon (solo lectura) más el
# paso 44 aplicado en un clúster temporal. No escribe en Neon ni en el servidor.
#
# Uso:  NEON_HOST=... NEON_USER=... NEON_PASSWORD=... bash regenerar-desde-neon.sh
# La clave se pide por entorno para no dejarla en el repositorio.
set -u
export PATH="/c/Program Files/PostgreSQL/18/bin:$PATH"
unset PGSSLMODE
DOC="C:/Users/Jose Miguel/Desktop/practica profecional/documentacion/base-de-datos"
DATOS="$LOCALAPPDATA/Temp/pgdoc45"
PUERTO=5545
BASE=mpaz_doc45
PASO="C:/Users/Jose Miguel/Desktop/practica profecional/mpaz-matricula/database/modulos/matricula/pasos/44-auditoria-configuracion.sql"

rm -rf "$DATOS"
initdb -D "$DATOS" -U postgres --auth=trust -E UTF8 --locale=C > /dev/null 2>&1 || exit 1
pg_ctl -D "$DATOS" -o "-p $PUERTO" -l /tmp/pg45.log start > /dev/null 2>&1 || exit 1
sleep 3
createdb -h 127.0.0.1 -p $PUERTO -U postgres "$BASE" || exit 1

# Respaldo de Neon, solo lectura.
PGSSLMODE=require PGPASSWORD="${NEON_PASSWORD:?falta NEON_PASSWORD}" pg_dump \
  -h "${NEON_HOST:?falta NEON_HOST}" -p "${NEON_PORT:-5432}" \
  -U "${NEON_USER:-neondb_owner}" -d "${NEON_DB:-mpaz}" \
  --no-owner --no-privileges --no-statistics \
  -f /tmp/neon45.sql || exit 1

# pg_dump 18 escribe SET (pg_attver=...) que no todas las versiones aceptan.
grep -v 'SET (pg_attver=' /tmp/neon45.sql > /tmp/neon45b.sql

psql -q -h 127.0.0.1 -p $PUERTO -U postgres -d "$BASE" -f /tmp/neon45b.sql > /tmp/restore45.log 2>&1
echo "restore_errores=$(grep -c '^psql:.*ERROR' /tmp/restore45.log)"

psql -q -h 127.0.0.1 -p $PUERTO -U postgres -d "$BASE" -f "$PASO" > /tmp/paso45.log 2>&1
echo "paso44_errores=$(grep -c '^psql:.*ERROR' /tmp/paso45.log)"

psql -h 127.0.0.1 -p $PUERTO -U postgres -d "$BASE" -At -c \
  "select 'triggers=' || count(*) from pg_trigger t join pg_class c on c.oid=t.tgrelid join pg_namespace n on n.oid=c.relnamespace where n.nspname='mpaz_matricula' and not t.tgisinternal;"

cd "$DOC" || exit 1
PGHOST=127.0.0.1 PGPORT=$PUERTO PGUSER=postgres PGDATABASE="$BASE" python generar.py || exit 1
pdflatex -interaction=nonstopmode documentacion-base-datos.tex > /dev/null 2>&1
pdflatex -interaction=nonstopmode documentacion-base-datos.tex > /dev/null 2>&1
echo "FIN errores=$(grep -cE '^ ! ' documentacion-base-datos.log) overfull=$(grep -c Overfull documentacion-base-datos.log) paginas=$(pdfinfo documentacion-base-datos.pdf | awk '/^Pages/{print $2}')"
grep -o "El esquema tiene [0-9]* disparadores" bloques/03-programacion.tex
