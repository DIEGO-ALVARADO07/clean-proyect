# Arquitectura, stack, hosting y estructura del código

**Versión:** 0.1 · **Fecha:** 2026-12-14 · Complementa al [SRS](01-SRS-especificacion-requisitos.md).

> La Fase 0 del backend ya existe (ver sección 7.1). Se **reutiliza el patrón de `car-proyect`**: monolito modular en .NET 10, PostgreSQL con Row Level Security y el módulo Plataforma ya probado. Las razones para no usar microservicios están en la [vigilancia, A.3](04-vigilancia-tecnologica.md#a3-qué-se-cambia).

---

## 1. Stack tecnológico

| Capa | Tecnología | Por qué |
|---|---|---|
| API | ASP.NET Core, **.NET 10 LTS** (soporte hasta nov-2028) | Mismo stack que `car-proyect`; se reutiliza Plataforma, SharedKernel y las pruebas de aislamiento. |
| ORM | EF Core 10 + Npgsql | *Named query filters* (Tenant, SoftDelete) + RLS. |
| Base de datos | **PostgreSQL 18** (+ PostGIS cuando llegue el mapa avanzado y las rutas, Fase 3) | RLS, JSONB, `uuidv7()`. Al inicio basta con latitud y longitud en columnas `numeric`. |
| App interna (oficina y técnicos) | **Angular 22** + Angular Material (MIT), **PWA** instalable | Misma base que `car-proyect`. La PWA cubre el MVP; Ionic/Capacitor 8 para tiendas en Fase 3. |
| Cola local en el celular | IndexedDB (librería Dexie) + Service Worker | Guardar fotos y formularios sin señal y subirlos al volver la conexión (RF-FLD-06). |
| Sitio público de cada empresa | **Razor Pages** de ASP.NET Core (renderizado en el servidor) | SEO sin JavaScript pesado, sin otro servidor Node. Se resuelve la empresa por subdominio o dominio propio. |
| Widget embebible | Script ligero que abre el formulario en un `iframe` | Una línea de código en el sitio de la empresa. |
| Trabajos programados | Hangfire (almacenamiento PostgreSQL) | Recordatorios, recurrencias, seguimientos, reintentos. |
| PDF | QuestPDF | Cotizaciones, facturas, certificados (licencia Community < US$1M/año). |
| Correo | **Resend** o **Amazon SES** con dominio del producto (SPF, DKIM, DMARC) | Gmail SMTP no sirve para correos a clientes finales en EE. UU. (límites y entregabilidad). |
| SMS (Fase 2) | Twilio como plataforma ISV (marcas y campañas 10DLC por empresa) | Ver RG-02 en la vigilancia. |
| Pagos (Fase 2) | **Stripe Connect** (cuentas Express o Standard por empresa) + Stripe Elements / Checkout | El dinero va directo a la empresa; la plataforma puede cobrar una comisión. Requiere resolver RG-01 (LLC en EE. UU.). |
| Mapas y direcciones | Google Maps Platform (autocompletado de direcciones, geocodificación, mapa) | La validación de direcciones es la base de la agenda y de las rutas futuras. Tiene cuota gratuita mensual por producto; vigilar el consumo. |
| Antispam | Cloudflare Turnstile | Gratis, sin CAPTCHA molesto. |
| Archivos | **Cloudflare R2** (S3 compatible, sin costo de salida) | Fotos de campo, PDFs, logos. |
| Errores y logs | Sentry (plan gratis) + Serilog | Igual que `car-proyect`. |
| Pruebas | xUnit, Testcontainers (PostgreSQL), Playwright | Integración con BD real y pruebas de punta a punta. |
| CI/CD | GitHub Actions → imágenes en GitHub Container Registry → despliegue por SSH en el VPS | Mismo contenedor en local y producción. |

---

## 2. Vista de arquitectura

```mermaid
flowchart LR
    subgraph Usuarios
        OF[Oficina / Dueño - web]
        TE[Técnico - PWA en el celular]
        CL[Cliente final - enlaces por correo]
        VI[Visitante - página pública o widget]
    end
    subgraph VPS[VPS en EE. UU.]
        CA[Caddy - HTTPS automático]
        API[API .NET 10 - monolito modular<br/>+ Razor Pages públicas]
        HF[Hangfire]
        DB[(PostgreSQL 18 + RLS)]
    end
    subgraph Externos
        R2[(Cloudflare R2)]
        EM[Resend / SES]
        ST[Stripe Connect - Fase 2]
        TW[Twilio SMS - Fase 2]
        GM[Google Maps]
    end
    OF & TE & CL & VI --> CF[Cloudflare DNS + proxy] --> CA --> API
    API --> DB
    HF --> DB
    API --> R2
    HF --> EM
    HF --> TW
    API --> ST
    ST -. webhooks .-> API
    TW -. webhooks STOP/estado .-> API
    API --> GM
```

### 2.1 Módulos (contextos de negocio)

| Módulo | Contenido | Origen |
|---|---|---|
| **Plataforma** | Empresas, usuarios, roles, permisos, JWT, invitaciones, Super Admin | Se copia de `car-proyect` y se adapta (roles DUEÑO / OFICINA / TÉCNICO, idioma, zona horaria de EE. UU.). |
| **Clientes** | Clientes, contactos, propiedades, superficies, notas de acceso, etiquetas, importación | Nuevo. |
| **Presencia** | Página pública, galería, formulario de solicitud, widget, prospectos | Nuevo. |
| **Tarifas** | Price Book: servicios, unidades, modificadores, paquetes, impuestos | Nuevo. |
| **Cotizaciones** | Cotizaciones, opciones, líneas, aprobación y firma | Nuevo. |
| **Trabajos** | Trabajos, recurrencias, visitas, cuadrillas, agenda | Nuevo. |
| **Campo** | Ejecución de visitas: fotos, checklists, daños, firma, tiempos | Nuevo. |
| **Facturacion** | Facturas, pagos, depósitos, (Fase 2) Stripe | Nuevo. |
| **Comunicaciones** | Correo, SMS, plantillas, consentimientos, registro de envíos, reseñas | Nuevo (el enrutador de notificaciones de `car-proyect` sirve de base). |
| **Auditoria** | Registro de cambios | Se copia de `car-proyect`. |

Las reglas de comunicación entre módulos son las mismas que en `car-proyect`: contratos públicos pequeños, eventos de dominio internos (ej. `CotizacionAprobada` → Trabajos crea el trabajo; `VisitaTerminada` → Facturacion prepara la factura y Comunicaciones pide la reseña) y **una conexión y una transacción por petición** para la consistencia entre módulos.

### 2.2 Multitenancy
Igual que en `car-proyect`, sección 2.2: `tenant_id` dentro del JWT, filtro "Tenant" de EF Core, usuario de base de datos sin privilegios sujeto a RLS, y pruebas automáticas que intentan cruzar empresas.

**Diferencia:** las páginas públicas y los enlaces del cliente final no tienen JWT. La empresa se resuelve así:
- **Página pública:** por el host (`acme.<dominio-producto>` o `www.acme-washing.com`) → tabla `dominios_empresa`.
- **Enlaces de cotización o factura:** por el token del enlace → tabla `enlaces_cliente` (token con hash, propósito, vencimiento).

En ambos casos la resolución se hace en un bloque acotado con `ElevarAccesoSistema()` y, una vez conocida la empresa, se fija `app.tenant_id` como en cualquier petición.

### 2.3 Fotos de campo

```mermaid
sequenceDiagram
    participant T as Técnico (PWA)
    participant IDB as IndexedDB (celular)
    participant API as API
    participant R2 as Cloudflare R2
    T->>T: Captura, comprime (~1.600 px), lee GPS y hora
    T->>IDB: Guarda foto + metadatos (pendiente)
    loop Cuando hay conexión
        IDB->>API: Pide URL de subida firmada
        API-->>IDB: URL temporal (5 min)
        IDB->>R2: Sube la foto directo (no pasa por el VPS)
        IDB->>API: Confirma (clave, hora de captura, GPS, superficie)
        API->>API: Guarda registro inalterable
    end
```

Subir directo a R2 evita que las fotos consuman ancho de banda y memoria del VPS.

---

## 3. Repositorio: monorepo

Backend y frontend en un solo repositorio, como en `car-proyect`. El cliente TypeScript se genera desde el OpenAPI del backend.

## 4. Estructura del código fuente propuesta

Espacio de nombres provisional: `Exteriores` (se cambia cuando exista el nombre comercial).

```
clean-proyect/
├── backend/
│   ├── Exteriores.slnx
│   ├── Directory.Build.props · Directory.Packages.props
│   ├── src/
│   │   ├── Api/                       # Host: Minimal APIs, middleware, Hangfire
│   │   │   ├── Endpoints/
│   │   │   └── Publico/               # Razor Pages: página pública, formulario, widget,
│   │   │                              # páginas de cotización y factura del cliente
│   │   ├── SharedKernel/              # Copiado de car-proyect
│   │   ├── SharedKernel.Infrastructure/
│   │   └── Modules/
│   │       ├── Plataforma/            # Copiado y adaptado de car-proyect
│   │       ├── Clientes/
│   │       ├── Presencia/
│   │       ├── Tarifas/
│   │       ├── Cotizaciones/
│   │       ├── Trabajos/
│   │       ├── Campo/
│   │       ├── Facturacion/
│   │       ├── Comunicaciones/
│   │       └── Auditoria/
│   └── tests/
│       ├── Modules.<Modulo>.UnitTests/
│       ├── IntegrationTests/          # Testcontainers + RLS
│       └── ArchitectureTests/
├── frontend/                          # Angular 22 PWA (oficina + técnico)
│   └── src/app/
│       ├── core/ · shared/ · api/ · layout/
│       ├── i18n/                      # en-US y es-US
│       └── features/
│           ├── super-admin/ · dashboard/ · clientes/ · prospectos/
│           ├── tarifas/ · cotizaciones/ · agenda/ · facturas/
│           ├── campo/                 # Vista del técnico (mobile first) + cola offline
│           └── configuracion/         # Usuarios, página pública, plantillas, checklists
├── infra/
│   ├── docker-compose.yml             # Desarrollo local
│   ├── produccion/                    # Compose y Caddyfile del VPS (ver sección 5)
│   └── scripts/                       # Respaldo y restauración
└── docs/
```

### 4.1 Convenciones
Las mismas de `car-proyect` (lenguaje ubicuo en español en el dominio, un caso de uso por comando o consulta, `/api/v1/...`, `decimal`/`numeric(14,2)` para dinero, UTC en BD, UUIDv7). Además:
- Textos de la interfaz siempre por clave de traducción, nunca escritos directamente.
- Medidas en unidades imperiales guardadas con su unidad (`pie2`, `pie_lineal`, `unidad`).

---

## 5. Hosting

### 5.1 Decisión: un VPS en EE. UU. compartido por los dos proyectos

| Aspecto | Decisión |
|---|---|
| Proveedor | **OVHcloud VPS-2**, centro de datos Vint Hill (Virginia). 4 vCPU, 8 GB RAM, 75 GB NVMe, ≈ US$10/mes (confirmar precio al contratar). |
| Alternativa | DigitalOcean (Nueva York) 2 vCPU / 4 GB ≈ US$24/mes, si se prefiere mejor soporte y documentación. |
| Por qué no Hetzner | Sus precios en EE. UU. subieron entre 2,5 y 2,9 veces en junio de 2026; ya no es la opción barata allí. |
| Por qué no un servidor en casa | IP residencial o compartida (CGNAT), cortes de luz e internet, puertos bloqueados; no es aceptable para una clienta de EE. UU. con datos y pagos. |
| Por qué EE. UU. (Virginia) | Baja latencia para la piloto y para Colombia (≈ 60–80 ms desde Bogotá); datos de clientes de EE. UU. alojados en EE. UU. |
| Sistema operativo | Ubuntu Server 24.04 LTS. |

### 5.2 Distribución en el servidor

```mermaid
flowchart TB
    INT[Internet] --> CF[Cloudflare DNS + proxy<br/>WAF y DDoS gratis]
    CF --> CADDY
    subgraph VPS[VPS OVHcloud - Docker Compose]
        CADDY[Caddy :443<br/>certificados automáticos]
        CADDY --> CARAPI[car-proyect API .NET]
        CADDY --> CARWEB[car-proyect web Angular - estático]
        CADDY --> EXTAPI[clean-proyect API .NET<br/>+ páginas públicas]
        CADDY --> EXTWEB[clean-proyect web Angular - estático]
        CARAPI --> PG[(PostgreSQL 18<br/>BD inventario + BD exteriores<br/>usuarios separados)]
        EXTAPI --> PG
        BK[Respaldo nocturno<br/>pg_dump + restic] --> PG
    end
    BK --> OFF[(R2 o Backblaze B2<br/>fuera del servidor)]
```

| Servicio | Memoria estimada |
|---|---|
| PostgreSQL 18 (dos bases) | 1–2 GB |
| API car-proyect + Hangfire | 300–500 MB |
| API clean-proyect + Hangfire + Razor Pages | 300–500 MB |
| Caddy y archivos estáticos | < 100 MB |
| Sistema y margen | 2–3 GB |
| **Total** | **≈ 4–6 GB de 8 GB** |

Esta configuración soporta con holgura decenas de usuarios a la vez y los primeros clientes de ambos SaaS. **Cuándo separar:** si un proyecto empieza a afectar el rendimiento del otro, si un cliente exige garantías de disponibilidad (SLA), o si la base supera ~50 % del disco. El paso natural es mover cada proyecto a su propio VPS o pasar la base a un servicio administrado.

### 5.3 Detalles de configuración

| Tema | Decisión |
|---|---|
| HTTPS | Caddy con certificados automáticos. Para **dominios propios de las empresas** (RF-WEB-01), Caddy *on-demand TLS* con una ruta de verificación que solo acepta dominios registrados en `dominios_empresa`. |
| DNS | Cloudflare (gratis) con proxy activo para los dominios del producto. |
| Base de datos | Puerto **no** expuesto a internet; solo accesible dentro de la red de Docker. Cada proyecto con su base, su usuario administrador (migraciones) y su usuario de aplicación sujeto a RLS. |
| Respaldos | `pg_dump` cada noche por base, cifrado con restic y enviado a R2 o Backblaze B2. Retención: 7 diarios, 4 semanales, 6 mensuales. **Prueba de restauración mensual.** Opcional: copia automática del VPS que ofrece OVHcloud. |
| Seguridad del servidor | Acceso SSH solo con llave, sin root ni contraseña; firewall `ufw` (solo 22, 80, 443); `fail2ban`; actualizaciones de seguridad automáticas. |
| Monitoreo | Uptime Kuma u UptimeRobot (gratis) para caídas; Sentry para errores; alerta de disco > 80 %. |
| Despliegue | GitHub Actions construye las imágenes y las publica en GHCR; un paso por SSH ejecuta `docker compose pull && docker compose up -d` y las migraciones. |
| Secretos | Archivo `.env` en el servidor con permisos restringidos, fuera del repositorio. |

### 5.4 Costo mensual estimado (inicio)

| Concepto | Costo |
|---|---|
| VPS OVHcloud VPS-2 | ≈ US$10 |
| Cloudflare (DNS, proxy, Turnstile) | US$0 |
| Cloudflare R2 (fotos y respaldos, primeros GB) | US$0–5 |
| Correo transaccional (Resend o SES, volumen inicial) | US$0–5 |
| Dominio del producto | ≈ US$1 (≈ US$12 al año) |
| Google Maps Platform (dentro de la cuota gratuita) | US$0 al inicio |
| **Total** | **≈ US$12–20/mes para los dos proyectos** |

Twilio (SMS) y Stripe se cobran por uso y los traslada cada empresa cliente (o se incluyen en el precio del plan).

> **Nota para `car-proyect`:** su documento de arquitectura (sección "Hosting inicial") todavía propone PostgreSQL administrado y Cloudflare Pages. Con esta decisión de VPS compartido hay que actualizarlo; la diferencia principal es que **los respaldos pasan a ser responsabilidad propia**.

---

## 6. Seguridad y cumplimiento por diseño

| Tema | Cómo se resuelve |
|---|---|
| Aislamiento entre empresas | Filtro EF Core + RLS + pruebas automáticas (heredado de `car-proyect`). |
| Tarjetas (PCI-DSS) | Nunca tocan nuestros servidores: Stripe Elements o Checkout → alcance SAQ A. |
| TCPA y 10DLC | Tabla `consentimientos` inalterable; validación de horario según la zona horaria del destinatario antes de encolar; webhooks de STOP/HELP; sin 10DLC aprobado no hay SMS. |
| CAN-SPAM | Todo correo de marketing con dirección física de la empresa y enlace de baja. Los transaccionales no lo requieren, pero se identifica a la empresa. |
| CCPA/CPRA | La plataforma actúa como *service provider*: exportación y borrado de datos de un cliente a pedido de la empresa (RF-CRM-09). |
| Evidencia de campo | Fotos y firmas inalterables con hora de captura y de subida, GPS y usuario. |

---

## 7. Hoja de ruta

| Fase | Duración estimada | Contenido | Entregable |
|---|---|---|---|
| **0 — Base** | 2 semanas | Repositorio, copia y adaptación de Plataforma desde `car-proyect`, Docker, CI, VPS configurado con respaldos y monitoreo | Empresas aisladas con inicio de sesión, desplegadas en el VPS |
| **1 — MVP piloto** | 8–10 semanas | Clientes y propiedades con importación, página pública + formulario + widget + prospectos, Price Book, cotizaciones con opciones y aprobación en línea, trabajos y agenda, vista del técnico con fotos, checklist y cola local, facturas y pagos manuales, correos, consentimientos, panel básico | Piloto en uso real |
| **2 — Cobro y retención** | 6–8 semanas | Stripe Connect (depósitos, pago en línea, tarjeta guardada), registro 10DLC y SMS, aviso "en camino", reprogramación por clima, seguimientos automáticos, reseñas de Google, reportes de margen | La piloto cobra y se comunica desde la plataforma |
| **3 — Operación avanzada** | 8–12 semanas | App Android/iOS (Capacitor), offline completo, rutas (Google Route Optimization u OR-Tools, validadas con datos históricos), medición satelital, cotización instantánea, químicos y SDS, bitácora ambiental | Diferenciadores frente a Jobber y Housecall Pro |
| **4 — SaaS comercial** | continuo | Sitio de marketing del producto, registro por autoservicio, planes y suscripciones (Stripe Billing), importación desde Jobber/CSV, QuickBooks, 2FA, asistente de IA | Venta a nuevas empresas |

### 7.1 Estado de la Fase 0 (2026-12-14)

| Entregable | Estado |
|---|---|
| Solución `backend/Exteriores.slnx`: SharedKernel, SharedKernel.Infrastructure y Plataforma copiados de `car-proyect` y adaptados | Listo |
| Empresas para EE. UU. (estado, EIN, zona horaria IANA, USD, idioma por defecto) y planes STARTER / PRO | Listo |
| Roles base DUEÑO, OFICINA, TÉCNICO con el catálogo de permisos del SRS | Listo |
| Inicio de sesión JWT con renovación rotativa y bloqueo tras 5 intentos | Listo (heredado) |
| Invitación de usuarios por correo con enlace de un solo uso (correo en el log hasta la Fase 1) | Listo |
| Suspensión y reactivación de empresas; idioma por usuario | Listo |
| Aislamiento: filtro de EF Core + Row Level Security + pruebas que intentan cruzar empresas | Listo (23 pruebas en verde) |
| Bitácora de auditoría de solo inserción | Listo (heredado) |
| Dockerfile (API + migrador con *EF bundle*) y `infra/servidor` (Caddy, PostgreSQL con una base por proyecto, respaldos con restic, endurecimiento de Ubuntu) | Listo y probado en local |
| CI en GitHub Actions y despliegue manual a GHCR + VPS | CI en verde en GitHub (backend y frontend); despliegue aún sin ejecutar |
| Recuperación de contraseña por correo | Pendiente (Fase 1, junto con el proveedor de correo) |
| Frontend Angular 22 PWA: login, aceptar invitación, equipo, empresas, idioma EN / ES, sesión con renovación automática | Listo (9 pruebas unitarias; flujo completo probado en el navegador) |
| Imagen Docker de la app web y sitio `app.<dominio>` en Caddy con `/api` en el mismo origen y CSP estricta | Listo y probado en local |
| Librería de componentes | **Decidido (D-02): Angular Material (MIT)** en lugar de PrimeNG 22, que exige licencia PrimeUI. Misma decisión para car-proyect. |
| VPS contratado, DNS y respaldos funcionando | Pendiente (requiere contratar el VPS y el dominio) |

### 7.2 Avance de la Fase 1 (2026-12-16)

| Entregable | Estado |
|---|---|
| Módulo **Clientes y propiedades** (`backend/src/Modules/Clientes`): clientes persona o empresa con contactos (teléfono en E.164, correo), etiquetas y fuente; propiedades con dirección de EE. UU., tipo, pisos y zona horaria; varios clientes por propiedad con rol y uno solo al que se factura; ficha técnica de superficies medidas; notas de acceso con notas sensibles (RF-CRM-01 a 04, 06, 08) | Listo: API, migración con RLS en las 6 tablas y llaves compuestas por empresa, 9 pruebas de integración |
| Pantallas web: lista con búsqueda (nombre, teléfono, correo, dirección), ficha del cliente, alta con la primera dirección, propiedad con vínculos, superficies y notas | Listo, probado en el navegador (escritorio, celular, EN / ES) |
| Notas sensibles (RF-CRM-08) | Parcial: hoy las ve quien gestiona clientes; el técnico las verá el día de su visita cuando exista la agenda |
| Historial de la propiedad (RF-CRM-05) | Pendiente: se arma cuando existan cotizaciones, trabajos y facturas |
| Importar clientes desde Excel/CSV (RF-CRM-07) | Pendiente: se adapta el módulo Importacion de `car-proyect` |
| Geocodificación de la dirección (latitud y longitud) | Pendiente: las columnas existen; falta elegir proveedor (Google o Census Geocoder, que es gratis) |

**Antes de la Fase 2 hay que resolver:** la cuenta de plataforma de Stripe (RG-01, probablemente una LLC en EE. UU.) y la cuenta ISV de Twilio (RG-02).
