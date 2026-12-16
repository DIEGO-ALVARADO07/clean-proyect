# App web (Angular PWA) servida como archivos estáticos.
#   docker build -t exteriores-web frontend

FROM node:24-alpine AS build
WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
RUN npm run build -- --configuration production

FROM caddy:2-alpine AS web
COPY Caddyfile /etc/caddy/Caddyfile
COPY --from=build /app/dist/exteriores-web/browser /srv
EXPOSE 8080
