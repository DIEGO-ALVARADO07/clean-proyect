# App web (Angular PWA) servida como archivos estáticos.
#   docker build -t exteriores-web frontend

FROM node:24-alpine AS build
WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
# Clave de PrimeUI (opcional): docker build --build-arg PRIMENG_LICENSE=... frontend
ARG PRIMENG_LICENSE=""
RUN PRIMENG_LICENSE="$PRIMENG_LICENSE" npm run build -- --configuration production

FROM caddy:2-alpine AS web
COPY Caddyfile /etc/caddy/Caddyfile
COPY --from=build /app/dist/exteriores-web/browser /srv
EXPOSE 8080
