# Esquema completo de `mpaz_matricula`

Un solo archivo con toda la estructura del esquema: tablas, columnas, tipos,
claves, reglas, índices, funciones, triggers y vistas.

**Archivo:** `mpaz_matricula-esquema.sql`
**Generado:** 10-12-2026, desde la base en uso (Neon, base `mpaz`,
PostgreSQL 18.7).
**Qué incluye:** sólo estructura. No trae filas, no trae contraseñas, no trae
dueños ni permisos.
**Tamaño:** 46 tablas, 79 índices, 48 triggers, 60 funciones.

## Cómo se generó

```bash
pg_dump "$CONEXION" --schema-only --schema=mpaz_matricula \
  --no-owner --no-privileges --no-tablespaces > mpaz_matricula-esquema.sql
```

Se usó el `pg_dump` 18 del servidor, porque el servidor de la base es 18.7 y el
cliente 16 no acepta una versión mayor.

## Cómo se usa

- **Leer el esquema sin abrir la base.** Sirve para revisar o comparar.
- **Crear una base vacía con esta estructura:**

  ```bash
  createdb mpaz_revision
  psql -v ON_ERROR_STOP=1 -d mpaz_revision -f mpaz_matricula-esquema.sql
  ```

  El archivo trae el `CREATE SCHEMA mpaz_matricula` y su `search_path`. No crea
  el rol de aplicación ni carga datos: para eso están `aplicar.sh` y
  `instalacion/`.
- **Comparar contra otra base:** cargarlo en una base vacía y revisar
  diferencias de tablas, columnas o índices.

## Reglas

- No se edita a mano. Si cambia el esquema, se aplica el paso nuevo en
  `modulos/matricula/pasos/` y se vuelve a generar este archivo.
- No reemplaza a `pasos/` ni a `instalacion/`: esos son la fuente de
  mantenimiento. Este archivo es una foto del esquema en uso.
- Cuando el esquema cambie, anotar la fecha nueva en esta página.
