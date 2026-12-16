# SaaS para empresas de limpieza de exteriores (EE. UU.)

Plataforma multiempresa (multitenant) para empresas de lavado a presión, lavado suave, ventanas y canaletas: **clientes y propiedades, página pública con solicitud de cotización, Price Book, cotizaciones con aprobación en línea, agenda, ejecución en campo con fotos y checklists, facturación y pagos.**

> Nombre comercial pendiente. Cliente piloto: una empresa de limpieza de exteriores en EE. UU.
> Estado: **Fase 0 (base) lista en código**: empresas aisladas (filtro de EF Core + Row Level Security), inicio de sesión con JWT, roles DUEÑO / OFICINA / TÉCNICO, invitación de usuarios, suspensión de empresas, idioma por usuario (inglés / español) y bitácora de auditoría, con su app web (PWA). Falta el despliegue real en el VPS.

## Estructura del repositorio

```
clean-proyect/
├── backend/          API .NET 10 (monolito modular) — Exteriores.slnx
├── frontend/         Angular 22 PWA (oficina y técnicos) con PrimeNG
├── infra/            docker-compose de desarrollo
│   └── servidor/     VPS de producción compartido con car-proyect (Caddy, PostgreSQL, respaldos)
├── .github/workflows CI (compilar + pruebas) y despliegue manual
└── docs/             Requisitos, arquitectura, modelo de datos y vigilancia tecnológica
```

La documentación completa está en [docs/README.md](docs/README.md).

## Relación con `car-proyect`

Se usa el mismo stack y el mismo patrón (monolito modular, PostgreSQL con Row Level Security). El módulo **Plataforma** (empresas, usuarios, roles, JWT, aislamiento) se copia de `car-proyect` y se adapta. Ambos proyectos se despliegan en el **mismo VPS** al inicio (ver [arquitectura, sección 5](docs/02-arquitectura-y-src.md#5-hosting)).

## Requisitos para desarrollar

| Herramienta | Versión | Para qué |
|---|---|---|
| .NET SDK | 10 (LTS) | API |
| Docker Desktop | reciente | PostgreSQL local |
| Node.js | 22.22+ o 24 LTS | Frontend |
| Git | reciente | Control de versiones |

## Backend

PostgreSQL de desarrollo (puerto **5433**, para convivir con car-proyect en el 5432):

```powershell
Copy-Item infra/.env.example infra/.env   # y cambiar las contraseñas
docker compose -f infra/docker-compose.yml up -d
```

Primera vez (secretos locales, nunca en el repositorio):

```powershell
cd backend
dotnet tool restore
# Dos conexiones con los valores de infra/.env:
#  - ExterioresMigraciones: administrador (dueño de las tablas), solo para "dotnet ef".
#  - Exteriores: exteriores_app, sin privilegios y sujeto a Row Level Security; la usa la API.
dotnet user-secrets set "ConnectionStrings:ExterioresMigraciones" "Host=localhost;Port=5433;Database=exteriores;Username=exteriores_admin;Password=<POSTGRES_PASSWORD>" --project src/Api
dotnet user-secrets set "ConnectionStrings:Exteriores" "Host=localhost;Port=5433;Database=exteriores;Username=exteriores_app;Password=<APP_DB_PASSWORD>" --project src/Api
dotnet user-secrets set "Jwt:SigningKey" "<texto aleatorio de 48+ caracteres>" --project src/Api
# Super Admin que se crea al arrancar si todavía no existe ninguno:
dotnet user-secrets set "SuperAdmin:Email" "superadmin@exteriores.test" --project src/Api
dotnet user-secrets set "SuperAdmin:Password" "<contraseña con letras y números, 8+>" --project src/Api
dotnet ef database update --project src/Modules/Plataforma/Exteriores.Plataforma.Infrastructure --startup-project src/Api --context PlataformaDbContext
```

Ejecutar (`http://localhost:5189`, OpenAPI en `/openapi/v1.json`, salud en `/salud`):

```powershell
dotnet run --project src/Api --launch-profile http
```

Pruebas (levantan un PostgreSQL 18 temporal con Docker):

```powershell
dotnet test --solution Exteriores.slnx
```

En desarrollo los correos (por ejemplo, las invitaciones) **no se envían**: quedan en el log de la API con su enlace.

### Endpoints de la Fase 0

| Método y ruta | Quién | Qué hace |
|---|---|---|
| `POST /api/v1/auth/login`, `/refresh`, `/logout` | Cualquiera | Sesión con token de acceso de 15 min y token de renovación rotativo |
| `GET /api/v1/auth/yo` · `PUT /api/v1/auth/yo/idioma` | Usuario con sesión | Datos de la sesión; idioma `en` o `es` |
| `POST /api/v1/auth/aceptar-invitacion` | Invitado | Crea su contraseña con el enlace del correo |
| `POST /api/v1/admin/empresas` · `/{id}/suspender` · `/{id}/reactivar` | Super Admin | Alta de empresa con su Dueño; suspensión y reactivación |
| `GET /api/v1/admin/empresas` | Super Admin | Empresas con su plan, estado y número de usuarios |
| `GET /api/v1/admin/auditoria` | Super Admin | Bitácora de todas las empresas |
| `GET /api/v1/usuarios` · `POST /api/v1/usuarios/invitaciones` | Dueño | Usuarios de su empresa; invitar OFICINA o TECNICO |
| `GET /api/v1/auditoria` | Dueño | Bitácora de su empresa |

## Frontend

```powershell
cd frontend
npm install
npm start          # http://localhost:4200, con proxy de /api hacia la API en el 5189
npm test -- --watch=false
npm run build
```

| Pantalla | Quién | Qué hace |
|---|---|---|
| `/login` | Cualquiera | Inicio de sesión, con selector EN / ES |
| `/aceptar-invitacion?token=…` | Invitado | Crea su contraseña (enlace del correo; en desarrollo está en el log de la API) |
| `/inicio` | Con sesión | Bienvenida y lo que viene |
| `/equipo` | Dueño | Lista del equipo e invitaciones |
| `/empresas` | Super Admin | Alta de empresas, suspender y reactivar |

El idioma sale del usuario (se guarda en el servidor); sin sesión, del navegador. Los textos están en `src/app/core/i18n/textos.ts`, y los errores de la API se traducen por su `code`.

### Licencia de PrimeNG

Desde la versión 22, PrimeNG pide una clave de licencia; sin ella la app funciona pero muestra el aviso "Invalid PrimeUI License". La licencia comunitaria es gratis mientras la empresa tenga menos de US$1M de ingresos, menos de 5 desarrolladores y menos de 10 empleados, y se renueva cada año ([términos](https://primeui.dev/licenses/community)). Se solicita en [primeui.store/primeui](https://primeui.store/primeui) → **Apply** (requiere cuenta). Una licencia cubre todos los proyectos del mismo desarrollador (también car-proyect).

**La clave no se sube al repositorio** (es público y los términos prohíben publicarla). Se inyecta al compilar:

| Dónde | Cómo |
|---|---|
| Tu PC | Guardar la clave en `frontend/.licencia-primeng` (ignorado por Git). `npm start`, `npm test` y `npm run build` la leen solos. |
| GitHub Actions | Secreto del repositorio `PRIMENG_LICENSE`; el workflow de despliegue la pasa a la imagen Docker. |
| Docker a mano | `docker build --build-arg PRIMENG_LICENSE=<clave> frontend` |

Alternativa sin licencia: la rama `frontend-material` reemplaza PrimeNG por Angular Material (MIT).

## Producción

Ver [infra/servidor/README.md](infra/servidor/README.md): preparar el VPS, DNS en Cloudflare, arrancar, respaldos y despliegue.
