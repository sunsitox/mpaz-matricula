#!/usr/bin/env bash
# Respaldo diario de la base local del portal (PostgreSQL 16, base mpaz).
# Conserva 14 dias. Reemplaza al respaldo historico de Neon.
set -euo pipefail
umask 077
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
DEST=/srv/mpaz-data/backups/matriculas
PGDUMP=/usr/lib/postgresql/16/bin/pg_dump
ENTORNO="$SCRIPT_DIR/privado/entorno.json"

PW="$(python3 - "$ENTORNO" <<'PY'
import json, re, sys
s = json.load(open(sys.argv[1], encoding="utf-8"))["ConnectionStrings__Default"]
m = re.search(r"Password=([^;]+)", s)
print(m.group(1) if m else "")
PY
)"
[ -n "$PW" ] || { echo "respaldar-base: falta la clave de la base en $ENTORNO" >&2; exit 1; }

mkdir -p "$DEST"
TS="$(date -u +%Y%m%dT%H%M%SZ)"
OUT="$DEST/mpaz-base-$TS.dump"

PGPASSWORD="$PW" "$PGDUMP" -h 127.0.0.1 -p 5432 -U mpaz_admin -d mpaz \
  --format=custom --file "$OUT" --no-password < /dev/null
[ -s "$OUT" ] || { echo "respaldar-base: dump vacio o ausente: $OUT" >&2; exit 1; }
chmod 600 "$OUT"
find "$DEST" -mindepth 1 -type f -name 'mpaz-base-*.dump' -mtime +14 -delete
echo "respaldar-base: OK $OUT ($(du -h "$OUT" | cut -f1))"
