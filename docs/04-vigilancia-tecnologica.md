# Vigilancia tecnológica — Software de control para limpieza de exteriores (EE. UU.)

**Fecha de corte:** 2026-12-14 · **Versión:** 0.1

El documento tiene dos partes:

- **Parte A — Análisis y decisiones:** qué se adopta, qué se cambia y qué se pospone. Es lo que manda sobre el SRS y la arquitectura.
- **Parte B — Documento base:** la vigilancia original recibida (2026-12-14), conservada como referencia.

> Las cifras de la Parte B (precios de la competencia, multas, costos de desarrollo, estadísticas de demandas) vienen en su mayoría de fuentes secundarias o de los propios proveedores. **Hay que confirmarlas** antes de usarlas en una propuesta comercial o en la fijación de precios del SaaS.

---

## Parte A — Análisis y decisiones

### A.1 Decisión de negocio

| # | Decisión | Fecha |
|---|---|---|
| D-01 | El producto es un **SaaS multiempresa para revender** a empresas de limpieza de exteriores en EE. UU. La primera usuaria (una empresa en EE. UU.) es el **cliente piloto**, no el único cliente. | 2026-12-14 |
| D-02 | La interfaz usa **Angular Material (MIT)** y no PrimeNG, en este proyecto y en car-proyect. PrimeNG 22 dejó de ser MIT: la licencia *Community* es gratis y se renueva cada año mientras la empresa tenga menos de US$1M de ingresos, menos de 5 desarrolladores y menos de 10 empleados; al superar cualquiera de esos límites cuesta US$599–799 por desarrollador. Como el plan es crecer vendiendo los SaaS, se evita depender de una licencia cuyas reglas ya cambiaron una vez, de la declaración anual y del manejo de la clave en el CI. Además, Material pesa menos en el celular (124 kB contra 166 kB al iniciar). La licencia *Community* obtenida el 2026-12-16 queda sin uso. | 2026-12-16 |

**Por qué importa:** la sección 5.3 de la Parte B concluye que, para **una sola** empresa operadora, sale más barato pagar un SaaS existente (QuoteIQ ≈ US$300/mes) que construir. Construir solo se justifica si el software se vende a muchas empresas. D-01 confirma ese caso.

### A.2 Qué se adopta tal cual

| Idea de la Parte B | Por qué se adopta |
|---|---|
| **CRM centrado en la propiedad** (§2.1) | Una dirección conserva su historial técnico aunque cambie el dueño o el inquilino. Es la entidad central del modelo de datos. |
| **Ciclo quote-to-cash completo** (§2.1, §2.3) | Prospecto → cotización → aprobación online → trabajo → factura → pago es el flujo del MVP. |
| **Price Book por unidad de medida** (§2.1) | Pie cuadrado, pie lineal, por ventana, por piso; modificadores por material y suciedad. |
| **Cotización con opciones Good-Better-Best** (§2.1) | Sube el ticket promedio con poco esfuerzo de desarrollo. |
| **Fotos de antes y después con GPS y hora** (§2.2) | Protege contra reclamos de daños preexistentes. Es barato de construir y muy visible para la clienta. |
| **Checklists de seguridad** (§2.2) | Plantillas configurables por servicio. |
| **Cumplimiento por diseño: TCPA, 10DLC, consentimientos** (§4.4) | La tabla `consentimientos` y las horas permitidas de envío existen desde la Fase 1, aunque los SMS lleguen en la Fase 2. |
| **Pagos tokenizados (Stripe), sin guardar tarjetas** (§4.4) | Mantiene el alcance PCI en el nivel más bajo (SAQ A). |
| **Validar rutas con datos históricos antes de usarlas en vivo** (§6.3) | Se aplica cuando llegue el módulo de rutas (Fase 3). |

### A.3 Qué se cambia

| Propuesta de la Parte B | Cambio | Motivo |
|---|---|---|
| Microservicios (NestJS/Go + Python FastAPI) con Kafka/RabbitMQ (§4.1) | **Monolito modular en .NET 10**, el mismo patrón de `car-proyect`. Trabajos en segundo plano con Hangfire. | Un equipo de una persona no puede mantener varios servicios, un bus de eventos y varios lenguajes. El monolito modular permite extraer un módulo después si hace falta. Se reutiliza el módulo Plataforma (empresas, usuarios, JWT, RLS) ya construido y probado en `car-proyect`. |
| Python para precios y rutas (§4.1) | Precios en C#. Rutas con **Google Route Optimization API** o **OR-Tools** (tiene paquete .NET) en Fase 3. | No hace falta otro lenguaje para las reglas de precios. OR-Tools tiene librería oficial para .NET. |
| Almacén analítico Kimball / Data Vault (§4.2) | **Vistas y consultas en PostgreSQL** hasta que haya volumen real. | Con decenas de empresas, los reportes caben en la base transaccional. |
| Hosting AWS ECS/Fargate, Cloud Run o Azure (§4.1) | **Un VPS en EE. UU.** (OVHcloud, Virginia) con Docker Compose, compartido con `car-proyect` al inicio. | Costo fijo de ≈ US$10–20/mes en vez de cientos. Ver [02-arquitectura](02-arquitectura-y-src.md#5-hosting). |
| App nativa offline-first desde el inicio (§2.2) | **PWA** con cola local de fotos y formularios en el MVP; app Capacitor y offline completo en Fase 3. | El offline completo es lo que más encarece un FSM (la propia tabla §5.1 lo pone en el nivel "Advanced"). La cola local cubre el caso real: subir fotos cuando vuelve la señal. |

### A.4 Qué se pospone (no entra en el MVP)

| Tema | Fase | Motivo |
|---|---|---|
| Optimización de rutas (VRP/VRPTW) | 3 | Con 1–2 cuadrillas no se nota la ganancia. Requiere datos históricos para calibrar. |
| Medición satelital y cotización autónoma (InstaQuote) | 3 | Gran diferenciador, pero depende de APIs de mapas con costo por uso. Primero, el Price Book manual. |
| Agentes de IA (voz 24/7, Autopilot, analítica en lenguaje natural) | 4 | Necesitan datos y flujos estables. La importación asistida de clientes desde hojas de cálculo sí puede adelantarse. |
| Certificado ambiental digital (CWA/NPDES) | 3 | Valioso para clientes comerciales (B2B). La piloto es residencial (por confirmar). |
| Calculadora de dilución química y visor SDS | 3 | Útil, pero no frena la operación diaria. |
| Mapas de prospección puerta a puerta | 4 | Nicho; Fieldset ya lo cubre. |
| Recepcionista de voz con IA | 4 | Costo por minuto y riesgo legal (grabación de llamadas, consentimiento por estado). |

### A.5 Observaciones sobre la Parte B

1. **Costos de desarrollo optimistas.** El rango de US$8–15k para un MVP (§5.1) asume un equipo con tarifas bajas y sin app móvil. Aquí el costo real es tiempo propio; conviene medir las fases en semanas, no en dólares.
2. **Fórmula del VRPTW (§4.3).** "Minimizar la suma de los máximos" no es la forma usual. Lo normal es minimizar la duración de la ruta más larga (`min max a_k`) o la suma de las duraciones (`min Σ a_k`). Se corregirá cuando se diseñe el módulo de rutas.
3. **Comparativa de SaaS (§5.3).** Útil para fijar precios: el producto debe quedar **por debajo de Jobber/Housecall Pro con sus add-ons** (US$900–1.600/mes para 5–10 personas) y competir con QuoteIQ (≈ US$300/mes) en funciones incluidas sin costo extra.
4. **Cifras legales.** Las multas de TCPA (US$500–1.500 por mensaje) y CAN-SPAM son correctas en orden de magnitud. El "283 % de crecimiento de demandas" debe confirmarse antes de citarlo a clientes.

### A.6 Riesgos nuevos que no aparecen en la Parte B

| # | Riesgo | Acción |
|---|---|---|
| RG-01 | **Stripe no estaría disponible para empresas con sede en Colombia** (según fuentes secundarias; falta confirmarlo en la lista oficial de Stripe). Stripe Connect exige que la cuenta de la plataforma esté en un país soportado y, de preferencia, en la misma región que las cuentas conectadas. | Confirmar en la página oficial de Stripe. Lo más probable es que haga falta una **LLC en EE. UU.** (por ejemplo vía Stripe Atlas u otro servicio de constitución) antes de cobrar en producción. Mientras tanto, el piloto puede **registrar pagos manuales** y usar el modo de prueba de Stripe. |
| RG-02 | **10DLC para un SaaS:** como plataforma (ISV), cada empresa cliente debe registrar **su propia marca** (con su EIN) bajo la cuenta de la plataforma en Twilio. | Flujo de registro guiado por empresa en Fase 2. Sin registro aprobado, la empresa no envía SMS. |
| RG-03 | **Impuesto sobre ventas (sales tax):** los servicios de limpieza tributan en algunos estados y no en otros; el propio SaaS también puede causar sales tax en algunos estados. | Tasas de impuesto configurables por empresa desde la Fase 1. Para la suscripción del SaaS, evaluar Stripe Tax en Fase 4. |
| RG-04 | **Contratos:** vender a empresas de EE. UU. exige términos de servicio, política de privacidad y un acuerdo de tratamiento de datos (la plataforma actúa como *service provider* bajo CCPA/CPRA). | Redactarlos (con abogado) antes del primer cliente que pague, no antes del piloto. |
| RG-05 | **Licencia de QuestPDF:** la licencia Community es gratis solo para empresas con ingresos menores a US$1M/año. | Válida al inicio; revisar al crecer. |

### A.7 Fuentes consultadas para la Parte A

- Precios de VPS en EE. UU. 2026: [Hetzner alternatives after the 2026 price rises](https://remarkablecloud.com/blog/hetzner-alternatives/), [Hetzner Cloud Pricing 2026](https://devshot.co/blog/hetzner-cloud-pricing), [OVHcloud VPS Review 2026: US Plans](https://bestusavps.com/reviews/ovh/), [OVHcloud VPS-2](https://vpsium.com/en/product/ovhcloud-vps-2), [Hetzner vs OVHcloud vs DigitalOcean 2026](https://dev.to/ahmetboz/hetzner-vs-ovhcloud-vs-digitalocean-in-2026-an-honest-comparison-for-developers-26a4).
- Stripe y Colombia (secundarias, por confirmar): [Global66 — Stripe Colombia](https://global66.com/blog/stripe-colombia/), [Stripe — Connect accounts](https://docs.stripe.com/docs/connect/accounts).

---

## Parte B — Documento base (recibido el 2026-12-14)

### 1. El nuevo estándar operativo: por qué el software genérico ya no basta

La industria de mantenimiento y limpieza de exteriores —lavado a presión (pressure washing), lavado suave (soft washing), limpieza de ventanas y desalojo de canaletas— atraviesa una transición desde la gestión artesanal hacia plataformas especializadas de gestión de servicios en campo (Field Service Management, FSM). Según Software Advice y Salesforce, entre el 35 % y el 43 % de las empresas de servicios en campo todavía dependen de hojas de cálculo, papel, llamadas y mensajería informal. Esta fragmentación genera pérdidas: solicitudes extraviadas, reportes de campo tardíos, insumos químicos sin trazabilidad y clientes que cancelan por falta de visibilidad sobre su servicio.

Un CRM genérico, un ERP contable o un CMMS resultan insuficientes para cuadrillas de exteriores. El software FSM especializado unifica el ciclo desde la prospección hasta el cobro (quote-to-cash). El caso del grupo Prasad documentado por Seven Square reporta, al centralizar quejas, asignaciones, reportes móviles y aprobaciones: −30 % en tiempo de resolución, −45 % en tareas manuales, +35 % en velocidad de despacho y +50 % en visibilidad operativa.

> La competitividad no reside en digitalizar una agenda, sino en integrar en una sola arquitectura la tarificación técnica, la optimización de rutas, la ejecución móvil sin conexión y el cumplimiento regulatorio automatizado.

### 2. Puntos clave de un sistema FSM: del prospecto al cobro

Tres cuellos de botella: fricción en la venta y cotización, opacidad en la ejecución en terreno y latencia entre el fin del trabajo y el ingreso de caja.

#### 2.1 Ciclo quote-to-cash y modelo centrado en la propiedad

El punto de partida es la **propiedad física** (Property-Centric CRM). Una dirección se vincula con varios actores (propietarios, administradores, inquilinos) y conserva su historial técnico: dimensiones, materiales de fachada, fotos previas, códigos de acceso y mascotas.

El módulo de cotización opera en oficina y en campo con **Price Books** que calculan tarifas por pie cuadrado o lineal según el material (madera, vinilo, estuco, concreto) y el grado de suciedad orgánica. ResponsiBid, Jobber y QuoteIQ usan propuestas multinivel (**Good-Better-Best**) donde el cliente elige adicionales (sellador, canaletas) en un portal (**Client Hub**), firma electrónicamente y paga un depósito que bloquea la cita.

#### 2.2 Ejecución móvil offline-first y evidencia georreferenciada

Cobertura intermitente → app iOS/Android **offline-first** con sincronización automática. Flujos en sitio:

1. **Inspección georreferenciada:** fotos y video de antes y después con GPS y hora (estándar CompanyCam) para documentar daños preexistentes.
2. **Checklists de seguridad:** EPP, válvulas de alivio, sellado de tomas eléctricas, pantallas y rieles de ventanas.
3. **Calculadoras de dilución química:** proporción de hipoclorito de sodio y surfactantes por superficie; registro del volumen consumido para el costeo.
4. **Hojas SDS sin conexión** exigidas por OSHA HazCom.

#### 2.3 Despacho inteligente, flujo de caja y retención

Tablero de despacho con GPS de técnicos para reasignar ante lluvia o viento; alertas SMS "On-My-Way" con ETA. Al terminar, factura descontando el depósito y cobro en el acto (QR, Tap to Pay o tarjeta guardada, bajo PCI-DSS). Facturación periódica automática para cuentas recurrentes y solicitud de reseña en Google Business Profile al validar el pago.

### 3. Ideas innovadoras para diferenciar el proyecto

#### 3.1 Medición fotogramétrica satelital y cotización autónoma
Como QuoteIQ (nativo) frente a Jobber o ServiceTitan (vía EagleView): delimitar polígonos de techos, entradas y fachadas sin visitar el inmueble, conectarlos al Price Book, ofrecer cuatro modalidades de presupuesto y firma electrónica nativa. El propietario se cotiza y agenda en línea (InstaQuote / InstaSchedule) desde la web o un QR en los camiones.

#### 3.2 Agentes de IA operativa
- **Recepcionista de voz 24/7:** responde, cotiza servicios estándar y agenda.
- **Comandos en lenguaje natural (Autopilot):** reprogramar todas las citas de un martes lluvioso, notificar clientes, facturar la semana.
- **Analítica conversacional y migración asistida** desde hojas de cálculo.

#### 3.3 Certificación ambiental digital (B2B)
Los administradores de propiedades comerciales responden por descargas ilícitas. Según J Racenstein, documentar las BMP justifica tarifas premium. Certificado automático al cerrar cada orden comercial: fotos de bermas y cubiertas de drenaje, galones recuperados, pH y punto de descarga autorizado.

#### 3.4 Prospección territorial y rentabilidad real
Mapas de puerta a puerta (como Fieldset) con conversión por vendedor y vecindario. Calculadora de tarifa horaria real con costeo por trabajo: gastos generales, mano de obra, químicos y tiempo en sitio → rentabilidad neta por servicio.

### 4. Vigilancia en desarrollo: arquitectura, rutas y cumplimiento

#### 4.1 Arquitectura propuesta
Microservicios en nube pública (AWS ECS/Fargate, Cloud Run, Azure). API Gateway con JWT y RBAC (administradores, despachadores, técnicos, clientes) con Auth0, Clerk o Cognito. Servicios transaccionales en Node.js (NestJS) o Go; rutas y precios dinámicos en Python (FastAPI). Kafka o RabbitMQ para tareas pesadas, Redis, S3 o R2 con CDN. React/Next.js en web y Flutter/React Native en móvil.

#### 4.2 Modelado de datos
PostgreSQL en 3FN con PostGIS. Entidades mínimas: `clients`, `properties`, `estimates`, `work_orders`, `work_order_tasks`, `technicians`, `technician_locations`, `invoices`, `environmental_logs`, `consent_records`. Patrones de referencia: ServiceNow (work orders, tareas, repuestos, habilidades, tarifas, SLA) y una capa analítica separada (Kimball o Data Vault 2.0).

#### 4.3 Motores de rutas (VRP / VRPTW)

| Enfoque | Mecanismo | Rendimiento | Cuándo |
|---|---|---|---|
| MILP con PuLP + Distance Matrix API | Programación entera exacta | ~4,24 s para 9 nodos y 3 vehículos | Prototipos y flotas muy pequeñas |
| Heurísticas / OR-Tools | Nearest Neighbour + 2-opt (−10,2 % en 40 paradas), SA, VNS, LNS | Segundos a minutos | Flotas medianas, sin licencias por visita |
| Google Route Optimization (GMPRO) | API en la nube con tráfico real (sucesora de Cloud Fleet Routing) | 2.000 envíos y 10 vehículos en < 30 s | Producción escalable |
| APIs regionales (ej. VIETMAP VRP) | REST con restricciones de vías y peajes | Rápida integración | Mercados específicos |

La calidad del dato (geocodificación, tiempos de servicio) importa tanto como el algoritmo. Para demanda del mismo día: inserción con holguras y reoptimización al superar ~10 % del volumen diario.

#### 4.4 Infraestructura regulatoria (EE. UU.)

| Marco | Exposición | Requerimiento | En el software |
|---|---|---|---|
| Clean Water Act / NPDES | EPA y estados; prohibido verter a drenajes pluviales | Contención y recuperación de escorrentía | Bitácora ambiental con fotos, volumen, pH y certificado de descarga |
| OSHA HazCom y estándar PCA P22 | Seguridad laboral | SDS accesibles; 9 variables (PSI, GPM, boquilla, distancia, ángulo, tipo, temperatura, químicos, velocidad) | Visor SDS offline y plantillas con las 9 variables |
| TCPA (47 U.S.C. § 227) | FCC y demandas privadas; US$500–1.500 por mensaje | Consentimiento previo (escrito para promociones); horario 8:00–21:00 | Tabla inalterable de consentimientos y validación de zona horaria |
| A2P 10DLC (TCR) | Operadores bloquean tráfico no registrado | Registro de marca (EIN) y campañas; palabras de baja | Registro guiado y webhooks STOP/HELP |
| CCPA/CPRA, PCI-DSS, BIPA, CAN-SPAM | Estatal y federal | Acceso y borrado; tokenización; TLS 1.3 y AES-256; consentimiento biométrico | Stripe Elements/Connect, cifrado, derecho al olvido |

### 5. Vigilancia en presupuesto

#### 5.1 Desarrollo a medida (Seven Square)

| Alcance | Contenido | Costo (USD) | Plazo |
|---|---|---|---|
| MVP | Órdenes, asignación, reportes simples, panel web | 8.000–15.000 | 6–10 semanas |
| Intermedio | App móvil, inventario, portal de clientes, SMS/email | 15.000–35.000 | 3–4 meses |
| Avanzado | Offline completo, cumplimiento ambiental, analítica | 35.000–70.000 | 4–6 meses |
| Empresarial | Multi-tenant, RBAC granular, alta escala | 70.000–150.000+ | 6–9+ meses |

#### 5.2 Costos recurrentes
GMPRO desde US$10 por 1.000 visitas (un vehículo) y US$30 por 1.000 (flota). Comisiones de Stripe/Square, SMS de Twilio, almacenamiento de fotos y hosting.

#### 5.3 Build vs. buy

| Plataforma | Precio base | Add-ons típicos | Equipo de 5 | Equipo de 10 |
|---|---|---|---|---|
| QuoteIQ | US$29–699/mes según usuarios | Medición satelital, IA, fotos e inventario incluidos en planes altos | ~US$300/mes | ~US$300/mes |
| Housecall Pro | US$79–329/mes + US$35/usuario | Propuestas, CompanyCam, ResponsiBid, NiceJob, voz, inventario | ~US$910+/mes | ~US$1.150+/mes |
| Jobber | US$49–499/mes + US$29/usuario | Recepcionista, marketing, CompanyCam, ResponsiBid, inventario, flota | ~US$1.209+/mes | ~US$1.644/mes |
| ServiceTitan | US$200–400 por técnico/mes + US$5–25k de configuración | Módulos Pro aparte | US$3.000–5.000/mes | US$4.100–6.600/mes |

Conclusión del documento base: para una empresa operadora es más eficiente un SaaS existente; construir se justifica para **comercializar un SaaS propio**, operar una franquicia multi-territorio o integrar telemetría ambiental e IA sin suscripciones fragmentadas.

### 6. Hoja de ruta propuesta en el documento base

1. **Descubrimiento y MVP (semanas 1–2):** mapear el flujo real; núcleo = órdenes, despacho, app con checklists y fotos, consentimiento TCPA/10DLC.
2. **Núcleo espacial y cumplimiento (semanas 3–10):** PostgreSQL/PostGIS, Stripe Connect, registro 10DLC, bitácora ambiental y plantillas PCA P22.
3. **Validación histórica de rutas (4 semanas antes de usarlas en vivo).**
4. **Lanzamiento controlado:** retroalimentación de técnicos en < 24 h; indicadores semanales (distancia por parada, puntualidad, tiempo de resolución, margen por trabajo).
