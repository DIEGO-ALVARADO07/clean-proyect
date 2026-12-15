#!/bin/sh
# Respaldo nocturno de cada base, cifrado con restic y enviado FUERA del servidor (R2 o B2).
# Programarlo con cron del usuario administrador (2:30 a. m. hora del servidor):
#   30 2 * * * /opt/servidor/scripts/respaldar.sh >> /opt/servidor/respaldos.log 2>&1
# Lee RESTIC_* y AWS_* de /opt/servidor/.env. Primera vez: restic init (ver README).
set -eu

DIR=/opt/servidor
set -a; . "$DIR/.env"; set +a

TEMPORAL=$(mktemp -d)
trap 'rm -rf "$TEMPORAL"' EXIT

for base in exteriores inventario; do
  if docker exec postgres psql -U postgres -Atc "SELECT 1 FROM pg_database WHERE datname='$base'" | grep -q 1; then
    docker exec postgres pg_dump -U postgres --format=custom --no-owner "$base" > "$TEMPORAL/$base.dump"
  fi
done

restic backup --tag postgres --host servidor "$TEMPORAL"
# Retención: 7 diarios, 4 semanales, 6 mensuales
restic forget --tag postgres --keep-daily 7 --keep-weekly 4 --keep-monthly 6 --prune
echo "$(date -u +%FT%TZ) respaldo correcto"
