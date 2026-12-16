# Servidor de producción compartido (VPS)

Un VPS en EE. UU. aloja **clean-proyect** y, más adelante, **car-proyect**. Decisión y costos en [docs/02-arquitectura-y-src.md, sección 5](../../docs/02-arquitectura-y-src.md#5-hosting).

| Archivo | Para qué |
|---|---|
| `docker-compose.yml` | Caddy (HTTPS), PostgreSQL 18 (una base por proyecto), API, app web y migrador de clean-proyect. car-proyect queda comentado. |
| `Caddyfile` | Dominios y proxy hacia cada API. |
| `postgres-init/01-crear-bases.sh` | Crea las bases `exteriores` e `inventario`, cada una con su administrador y su usuario de aplicación. |
| `scripts/preparar-servidor.sh` | Endurece Ubuntu (SSH solo con llave, firewall, fail2ban, parches automáticos) e instala Docker. |
| `scripts/respaldar.sh` | Respaldo nocturno cifrado de las bases hacia R2 o B2. |
| `.env.example` | Variables y secretos que hay que llenar en el servidor. |

## 1. Contratar y preparar el VPS

1. Crear el VPS: **OVHcloud VPS-2** (4 vCPU, 8 GB), centro de datos **Vint Hill (Virginia)**, **Ubuntu 24.04**. Confirmar precio al contratar.
2. En tu PC, si no tienes llave SSH: `ssh-keygen -t ed25519`.
3. Copiar el script al servidor y ejecutarlo como root (usa tu llave pública `~/.ssh/id_ed25519.pub`):
   ```sh
   scp infra/servidor/scripts/preparar-servidor.sh root@IP:/root/
   ssh root@IP "sh /root/preparar-servidor.sh admin '$(cat ~/.ssh/id_ed25519.pub)'"
   ```
4. Desde ahora entrar como `ssh admin@IP` (root y contraseñas quedan desactivados).

## 2. DNS en Cloudflare

1. Agregar el dominio del producto a Cloudflare (plan gratis).
2. Registros `A`: `app` y `api` → IP del VPS. Proxy activado (nube naranja). La app web vive en `app.<dominio>` y llama a `/api` en ese mismo dominio.
3. SSL/TLS → modo **Full (strict)**.

## 3. Configurar y arrancar

```sh
# En el servidor, como admin
cd /opt/servidor
# Copiar aquí docker-compose.yml, Caddyfile, postgres-init/ y scripts/ (scp o git clone)
cp .env.example .env && chmod 600 .env && nano .env      # llenar con claves de: openssl rand -base64 36
chmod +x scripts/*.sh postgres-init/*.sh
echo "$GHCR_TOKEN" | docker login ghcr.io -u USUARIO_GITHUB --password-stdin   # token de solo lectura de paquetes
docker compose --env-file .env pull
docker compose --env-file .env up -d postgres
docker compose --env-file .env run --rm exteriores-migrador
docker compose --env-file .env up -d
curl -s https://api.TU-DOMINIO/salud    # debe responder Healthy
# y abrir https://app.TU-DOMINIO en el navegador
```

El primer arranque crea el Super Admin con `EXTERIORES_SUPERADMIN_EMAIL` y `EXTERIORES_SUPERADMIN_PASSWORD`. Después de entrar la primera vez, se pueden borrar esas dos variables del `.env`.

## 4. Respaldos (obligatorio antes de tener datos reales)

1. Crear un bucket privado en Cloudflare R2 (o Backblaze B2) y una llave de acceso solo para ese bucket.
2. Llenar `RESTIC_*` y `AWS_*` en `.env`, y luego:
   ```sh
   set -a; . /opt/servidor/.env; set +a
   restic init
   /opt/servidor/scripts/respaldar.sh
   crontab -e    # agregar: 30 2 * * * /opt/servidor/scripts/respaldar.sh >> /opt/servidor/respaldos.log 2>&1
   ```
3. **Probar la restauración una vez al mes** en una base temporal:
   ```sh
   restic restore latest --target /tmp/restaurar
   docker exec -i postgres createdb -U postgres prueba_restauracion
   docker exec -i postgres pg_restore -U postgres -d prueba_restauracion < /tmp/restaurar/tmp/*/exteriores.dump
   docker exec -i postgres dropdb -U postgres prueba_restauracion
   ```

## 5. Monitoreo

- **Caídas:** UptimeRobot (gratis) revisando `https://api.TU-DOMINIO/salud` cada 5 minutos, con aviso por correo.
- **Errores de la aplicación:** Sentry (se integra en la Fase 1).
- **Disco:** `df -h` en cada despliegue; alerta si pasa del 80 %.

## 6. Desplegar una nueva versión

El workflow **Despliegue** de GitHub Actions (manual) publica las imágenes en GHCR y, si están configurados los secretos `VPS_HOST`, `VPS_USUARIO` y `VPS_LLAVE_SSH`, entra al servidor y ejecuta:

```sh
cd /opt/servidor && docker compose --env-file .env pull \
  && docker compose --env-file .env run --rm exteriores-migrador \
  && docker compose --env-file .env up -d
```
