#!/bin/sh
# Se ejecuta SOLO la primera vez que se crea el volumen de datos de PostgreSQL.
# Crea una base por proyecto, con su administrador (dueño de las tablas, para migraciones) y su
# usuario de aplicación (sin privilegios, sujeto a Row Level Security). Ningún usuario de un
# proyecto puede conectarse a la base del otro.
set -e

crear() {
  base="$1"; admin_pass="$2"; app_pass="$3"
  if [ -z "$admin_pass" ] || [ -z "$app_pass" ]; then
    echo "Faltan las contraseñas de $base: no se crea." >&2
    return 0
  fi
  psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname postgres \
    -v base="$base" -v admin="${base}_admin" -v app="${base}_app" \
    -v admin_pass="$admin_pass" -v app_pass="$app_pass" <<'EOSQL'
SELECT format('CREATE ROLE %I LOGIN PASSWORD %L NOSUPERUSER NOCREATEDB NOCREATEROLE', :'admin', :'admin_pass') \gexec
SELECT format('CREATE ROLE %I LOGIN PASSWORD %L NOSUPERUSER NOCREATEDB NOCREATEROLE NOBYPASSRLS', :'app', :'app_pass') \gexec
SELECT format('CREATE DATABASE %I OWNER %I', :'base', :'admin') \gexec
SELECT format('REVOKE ALL ON DATABASE %I FROM PUBLIC', :'base') \gexec
SELECT format('GRANT CONNECT ON DATABASE %I TO %I', :'base', :'app') \gexec
EOSQL
  # El esquema public de la base nueva pertenece al administrador del proyecto.
  psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname "$base" \
    -v admin="${base}_admin" -v app="${base}_app" <<'EOSQL'
SELECT format('ALTER SCHEMA public OWNER TO %I', :'admin') \gexec
SELECT format('GRANT USAGE ON SCHEMA public TO %I', :'app') \gexec
EOSQL
}

crear exteriores "$EXTERIORES_ADMIN_PASSWORD" "$EXTERIORES_APP_PASSWORD"
crear inventario "$INVENTARIO_ADMIN_PASSWORD" "$INVENTARIO_APP_PASSWORD"
