#!/usr/bin/env bash
# Dump nocturno de la base Neon (mpaz) en formato custom. Conserva 14 dias.
# Usa cliente 18 (/usr/lib/postgresql/18/bin) porque Neon corre PG18.
# --no-password + </dev/null: si falla pgpass, el cron falla en vez de colgarse.
set -euo pipefail
umask 077

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
DEST=/srv/mpaz-data/backups/matriculas
PGDUMP=/usr/lib/postgresql/18/bin/pg_dump
HOST=ep-lucky-wildflower-be8llkch-pooler.c-9.us-east-2.aws.neon.tech
PORT=5432
DBUSER=neondb_owner
DBNAME=mpaz

export PGPASSFILE="$SCRIPT_DIR/privado/pgpass-neon"
export PGSSLMODE=require
export PGCONNECT_TIMEOUT=30

if [ ! -f "$PGPASSFILE" ]; then
  echo "respaldar-neon: falta $PGPASSFILE (no se versiona, va solo en el servidor, permiso 600)" >&2
  exit 1
fi

mkdir -p "$DEST"
TS=$(date -u +%Y%m%dT%H%M%SZ)
OUT="$DEST/mpaz-$TS.dump"

"$PGDUMP" --no-password -h "$HOST" -p "$PORT" -U "$DBUSER" -d "$DBNAME" \
  --format=custom --file "$OUT" < /dev/null

if [ ! -s "$OUT" ]; then
  echo "respaldar-neon: dump vacio o ausente: $OUT" >&2
  exit 1
fi
chmod 600 "$OUT"

find "$DEST" -mindepth 1 -type f -name 'mpaz-*.dump' -mtime +14 -delete
