#!/usr/bin/env bash
# Actualiza el portal desde GitHub: baja la rama main, compila en una
# publicacion nueva, aplica los pasos SQL pendientes a la base local, cambia
# _servidor/actual y reinicia. Si el portal no responde, vuelve solo a la
# publicacion anterior.
#
# Pasos SQL: se aplican los archivos de database/modulos/matricula/pasos/ que
# todavia no esten en mpaz_matricula.paso_aplicado, en orden de nombre. Antes
# de aplicar el primero se respalda la base en _servidor/respaldos/. Los pasos
# 01 a 45 se registran como ya aplicados la primera vez, porque la base del
# colegio ya los tenia.
set -euo pipefail
cd -- "$(dirname -- "$0")/.."

REPO_URL="${REPO_URL:-https://github.com/sunsitox/mpaz-matricula.git}"
BRANCH="${BRANCH:-main}"
KEEP="${KEEP:-5}"
PORT=5101
PASOS_BASE=45

export DOTNET_ROOT="$PWD/_herramientas/dotnet"
export DOTNET_CLI_HOME="$PWD/_herramientas/cli-home"
export NUGET_PACKAGES="$PWD/_herramientas/nuget"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_NOLOGO=1
export DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1

aux="$PWD/_servidor"
mkdir -p "$aux/temporal" "$aux/publicaciones"
work="$(mktemp -d "$aux/temporal/actualizacion.XXXXXX")"
trap 'rm -rf "$work"' EXIT

echo "[1/6] Bajando $BRANCH desde $REPO_URL"
git clone --quiet --depth 1 --branch "$BRANCH" -- "$REPO_URL" "$work/fuente"
commit="$(git -C "$work/fuente" rev-parse --short HEAD)"
echo "      commit $commit"

echo "[2/6] Compilando"
fuente="$work/fuente"
if [ -f "$fuente/MarcelaPaz.Web/MarcelaPaz.Web.csproj" ]; then
    base_repo="$fuente"
elif [ -f "$fuente/mpaz-matricula/MarcelaPaz.Web/MarcelaPaz.Web.csproj" ]; then
    base_repo="$fuente/mpaz-matricula"
else
    echo "No se encontro MarcelaPaz.Web.csproj dentro del repositorio; no se activa nada." >&2
    exit 1
fi
csproj="$base_repo/MarcelaPaz.Web/MarcelaPaz.Web.csproj"
pasos_dir="$base_repo/database/modulos/matricula/pasos"

release="$aux/publicaciones/$(date -u +%Y%m%dT%H%M%SZ)"
"$DOTNET_ROOT/dotnet" publish "$csproj" \
    -c Release -r linux-x64 --self-contained false -o "$release" --nologo -v minimal
if [ ! -f "$release/MarcelaPaz.Web.dll" ]; then
    echo "La compilacion no genero MarcelaPaz.Web.dll; no se activa nada." >&2
    rm -rf "$release"
    exit 1
fi
echo "      publicacion $release"

echo "[2b/6] Verificando Docker (automatico, no bloquea si no esta instalado)"
docker_ctx=""
if [ -f "$base_repo/docker/Dockerfile" ]; then docker_ctx="$base_repo"; elif [ -f "$fuente/docker/Dockerfile" ]; then docker_ctx="$fuente"; fi
if [ -z "$docker_ctx" ]; then echo "      sin Dockerfile, se omite"; elif ! command -v docker >/dev/null 2>&1; then echo "      docker no instalado, se omite (no bloquea)"; else
  if docker build -f "$docker_ctx/docker/Dockerfile" -t mpaz-matricula:update "$docker_ctx" >/tmp/mpaz-docker-build.log 2>&1; then echo "      imagen Docker verificada"; elif sg docker -c "docker build -f '$docker_ctx/docker/Dockerfile' -t mpaz-matricula:update '$docker_ctx'" >>/tmp/mpaz-docker-build.log 2>&1; then echo "      imagen Docker verificada (via grupo docker)"; else echo "Docker build fallo, revisa /tmp/mpaz-docker-build.log; se continua con publicacion nativa." >&2; tail -20 /tmp/mpaz-docker-build.log >&2; fi
fi

echo "[3/6] Base de datos: pasos SQL pendientes"
cargar_conexion_bd() {
    local entorno="$aux/privado/entorno.json"
    if [ ! -f "$entorno" ]; then
        echo "Falta $entorno con la cadena de conexion del portal." >&2
        exit 1
    fi

    eval "$(python3 - "$entorno" <<'PY'
import json, shlex, sys
from urllib.parse import urlparse

datos = json.load(open(sys.argv[1], encoding="utf-8"))
cadena = datos.get("ConnectionStrings__Default", "").strip()
if not cadena:
    raise SystemExit("entorno.json no tiene ConnectionStrings__Default")

if cadena.startswith(("postgres://", "postgresql://")):
    u = urlparse(cadena)
    partes = {
        "Host": u.hostname or "",
        "Port": str(u.port or 5432),
        "Database": (u.path or "/").lstrip("/"),
        "Username": u.username or "",
        "Password": u.password or "",
    }
    soportados = {}
    for clave, valor in (p.split("=", 1) for p in (u.query or "").split("&") if "=" in p):
        if clave.lower() in ("sslmode", "ssl"):
            soportados["PGSSLMODE"] = valor
    partes.update(soportados)
else:
    partes = {}
    for trozo in cadena.split(";"):
        if "=" in trozo:
            clave, valor = trozo.split("=", 1)
            partes[clave.strip()] = valor.strip()

mapa = {
    "Host": "PGHOST",
    "Port": "PGPORT",
    "Database": "PGDATABASE",
    "Username": "PGUSER",
    "Password": "PGPASSWORD",
}
for clave, variable in mapa.items():
    valor = partes.get(clave, "")
    if valor:
        print(f"export {variable}={shlex.quote(valor)}")

modo_ssl = partes.get("SSL Mode") or partes.get("SslMode") or partes.get("sslmode") or ""
if not modo_ssl:
    modo_ssl = partes.get("PGSSLMODE", "")
if modo_ssl:
    print(f"export PGSSLMODE={shlex.quote(modo_ssl.lower())}")
PY
)"
    export PGCONNECT_TIMEOUT=15
}

if [ ! -d "$pasos_dir" ]; then
    echo "No encontre $pasos_dir en el repositorio; no se activa nada." >&2
    rm -rf "$release"
    exit 1
fi

psql_bin="$(command -v psql || true)"
pgdump_bin="$(command -v pg_dump || true)"
if [ -z "$psql_bin" ] || [ -z "$pgdump_bin" ]; then
    echo "No encuentro psql o pg_dump en el PATH; no se activa nada." >&2
    rm -rf "$release"
    exit 1
fi

cargar_conexion_bd

if ! "$psql_bin" -X -q -v ON_ERROR_STOP=1 -c "SELECT 1" >/dev/null; then
    echo "No pude conectarme a la base local; no se activa nada." >&2
    rm -rf "$release"
    exit 1
fi

"$psql_bin" -X -q -v ON_ERROR_STOP=1 <<'SQL'
CREATE TABLE IF NOT EXISTS mpaz_matricula.paso_aplicado (
    archivo      text PRIMARY KEY,
    aplicado_en  timestamptz NOT NULL DEFAULT now()
);
SQL

aplicados=$("$psql_bin" -X -A -t -q -v ON_ERROR_STOP=1 \
    -c "SELECT count(*) FROM mpaz_matricula.paso_aplicado")
if [ "$aplicados" = "0" ]; then
    for paso in "$pasos_dir"/*.sql; do
        [ -e "$paso" ] || continue
        archivo="$(basename "$paso")"
        numero="${archivo%%-*}"
        if [[ "$numero" =~ ^[0-9]+$ ]] && [ "$((10#$numero))" -le "$PASOS_BASE" ]; then
            "$psql_bin" -X -q -v ON_ERROR_STOP=1 \
                -c "INSERT INTO mpaz_matricula.paso_aplicado (archivo) VALUES ('$archivo') ON CONFLICT (archivo) DO NOTHING"
        fi
    done
    echo "      control creado; pasos 01 a $PASOS_BASE registrados como ya aplicados"
fi

pendientes=()
for paso in "$pasos_dir"/*.sql; do
    [ -e "$paso" ] || continue
    archivo="$(basename "$paso")"
    if ! "$psql_bin" -X -A -t -q -v ON_ERROR_STOP=1 \
        -c "SELECT 1 FROM mpaz_matricula.paso_aplicado WHERE archivo = '$archivo'" | grep -q '^1$'; then
        pendientes+=("$paso")
    fi
done

if [ "${#pendientes[@]}" -eq 0 ]; then
    echo "      sin pasos SQL pendientes"
else
    mkdir -p "$aux/respaldos"
    chmod 700 "$aux/respaldos"
    respaldo="$aux/respaldos/mpaz-$(date -u +%Y%m%dT%H%M%SZ).dump"
    "$pgdump_bin" --format=custom --file "$respaldo"
    if [ ! -s "$respaldo" ]; then
        echo "El respaldo de la base quedo vacio; no se activa nada." >&2
        rm -rf "$release"
        exit 1
    fi
    chmod 600 "$respaldo"
    echo "      respaldo de la base: $respaldo"

    for paso in "${pendientes[@]}"; do
        archivo="$(basename "$paso")"
        echo "      aplicando $archivo"
        "$psql_bin" -X -q -v ON_ERROR_STOP=1 -f "$paso"
        "$psql_bin" -X -q -v ON_ERROR_STOP=1 \
            -c "INSERT INTO mpaz_matricula.paso_aplicado (archivo) VALUES ('$archivo') ON CONFLICT (archivo) DO NOTHING"
    done
fi

anterior=""
if [ -L "$aux/actual" ]; then
    anterior="$(readlink -f "$aux/actual" || true)"
fi

echo "[4/6] Activando la publicacion nueva"
ln -sfn "$release" "$aux/actual.nueva"
mv -Tf "$aux/actual.nueva" "$aux/actual"
printf '%s\n' "$release" >"$aux/publicacion-preparada.txt"

echo "[5/6] Reiniciando el portal"
systemctl --user restart mpaz-matricula.service
if ! systemctl --user is-active --quiet mpaz-matricula-tunel.service; then
    systemctl --user start mpaz-matricula-tunel.service
fi

listo=0
code=""
for _ in $(seq 1 45); do
    code=$(curl -s -o /dev/null -w '%{http_code}' --max-time 3 -H 'Host: matricula.empaz.cl' "http://127.0.0.1:$PORT/" || true)
    if [ "$code" = "200" ] || [ "$code" = "302" ]; then
        listo=1
        break
    fi
    sleep 1
done

if [ "$listo" -eq 1 ]; then
    echo "[6/6] Portal en linea (HTTP $code) con el commit $commit"
    activa="$(readlink -f "$aux/actual")"
    n=0
    for dir in $(ls -1 "$aux/publicaciones" | sort -r); do
        n=$((n + 1))
        if [ "$n" -le "$KEEP" ]; then
            continue
        fi
        if [ "$aux/publicaciones/$dir" = "$activa" ]; then
            continue
        fi
        rm -rf "${aux:?}/publicaciones/${dir:?}"
        echo "      publicacion antigua eliminada: $dir"
    done
    exit 0
fi

echo "El portal no respondio con la publicacion nueva; volviendo atras." >&2
if [ -n "$anterior" ] && [ -d "$anterior" ]; then
    ln -sfn "$anterior" "$aux/actual.nueva"
    mv -Tf "$aux/actual.nueva" "$aux/actual"
    printf '%s\n' "$anterior" >"$aux/publicacion-preparada.txt"
    systemctl --user restart mpaz-matricula.service
    echo "Restaurada la publicacion anterior: $anterior" >&2
else
    echo "No habia publicacion anterior para restaurar." >&2
fi
echo "Nota: los pasos SQL aplicados no se revierten solos; el respaldo previo quedo en $aux/respaldos." >&2
echo "Revisa: journalctl --user -u mpaz-matricula -n 60 --no-pager" >&2
exit 1
