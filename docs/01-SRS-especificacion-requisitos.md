# Especificación de Requisitos de Software (SRS)

**Producto:** SaaS de gestión de servicios en campo para empresas de limpieza de exteriores en EE. UU. (nombre comercial por definir)
**Versión del documento:** 0.1, borrador para revisión
**Fecha:** 2026-12-14
**Estándar de referencia:** ISO/IEC/IEEE 29148

---

## 1. Introducción

### 1.1 Propósito
Definir **qué** debe hacer el sistema y **bajo qué condiciones** antes de escribir código. Es la base para priorizar, diseñar, probar y aceptar cada entrega.

### 1.2 Alcance del producto
SaaS **multiempresa (multitenant)** para empresas de lavado a presión, lavado suave, limpieza de ventanas y canaletas en EE. UU. Cada empresa puede:

- **centralizar sus clientes y propiedades** con el historial de cada dirección;
- **darse a conocer** con una página pública propia, un formulario de solicitud de cotización y un widget para su sitio web;
- **cotizar** con un catálogo de precios (Price Book) y enviar cotizaciones con opciones que el cliente aprueba en línea;
- **agendar y asignar** trabajos a sus cuadrillas;
- **ejecutar en campo** desde el celular: checklists, fotos de antes y después con GPS y hora, notas y firma;
- **facturar y cobrar** (pagos en línea en Fase 2; registro manual en Fase 1);
- **retener clientes** con trabajos recurrentes, recordatorios y solicitudes de reseña.

**Cliente piloto:** una empresa de limpieza de exteriores en EE. UU. (estado, tamaño y servicios por confirmar en el descubrimiento). El diseño es genérico para venderlo a otras empresas del sector.

### 1.3 Fuera de alcance del MVP

| Tema | Decisión |
|---|---|
| Optimización automática de rutas | Fase 3. En el MVP la agenda se ordena a mano, con el mapa como apoyo. |
| Medición satelital de superficies | Fase 3. En el MVP las medidas se ingresan a mano. |
| App nativa iOS/Android y modo offline completo | Fase 3. En el MVP: web instalable (PWA) con cola local de fotos. |
| SMS automáticos | Fase 2, después del registro 10DLC de cada empresa. En Fase 1: solo correo. |
| Cobro con tarjeta (Stripe) | Fase 2, cuando exista la cuenta de plataforma (ver RG-01 en la vigilancia). En Fase 1 los pagos se **registran** a mano. |
| Contabilidad (libros, balances) | **No.** Exportación a QuickBooks en Fase 4. |
| Nómina | **No.** Solo horas trabajadas por técnico, para costeo. |
| Agentes de IA y recepcionista de voz | Fase 4. |

### 1.4 Definiciones

| Término | Significado |
|---|---|
| **Plataforma / Super Admin** | Dueño del SaaS (tú). Administra empresas, planes y soporte. |
| **Empresa (tenant)** | Cada negocio de limpieza que usa el SaaS. Sus datos están aislados. |
| **Dueño (Owner)** | Administrador de una empresa. Ve precios, costos, ingresos y configuración. |
| **Oficina (Office)** | Usuario que atiende clientes, cotiza, agenda y factura. No ve configuración ni finanzas globales. |
| **Técnico (Technician)** | Miembro de cuadrilla. Ve solo sus trabajos del día y ejecuta en campo. |
| **Cliente** | Persona o empresa que contrata el servicio. Es un **registro**; accede a su portal solo por enlaces seguros, sin contraseña. |
| **Propiedad** | Dirección física donde se presta el servicio. Puede tener varios clientes vinculados (dueño, administrador, inquilino). |
| **Prospecto (Lead)** | Solicitud de cotización que aún no es cliente. |
| **Price Book** | Catálogo de servicios con su unidad de cobro y modificadores de precio. |
| **Cotización (Estimate)** | Propuesta de precio con una o varias **opciones** (Good-Better-Best). |
| **Trabajo (Job)** | Servicio aprobado. Tiene una o varias **visitas**; puede ser único o recurrente. |
| **Visita (Visit)** | Ejecución en una fecha y con una cuadrilla. Es lo que aparece en la agenda. |
| **Cuadrilla (Crew)** | Grupo de técnicos que sale junto. |
| **MoSCoW** | Prioridad: **M**ust, **S**hould, **C**ould, **W**on't now. |

### 1.5 Referencias
- [02-arquitectura-y-src.md](02-arquitectura-y-src.md): arquitectura, hosting y estructura del código.
- [03-modelo-de-datos.md](03-modelo-de-datos.md): entidades y relaciones.
- [04-vigilancia-tecnologica.md](04-vigilancia-tecnologica.md): estado del arte, competencia, normativa y decisiones.
- Proyecto hermano `car-proyect`: módulo Plataforma (empresas, usuarios, roles, JWT, RLS) que se reutiliza.

---

## 2. Descripción general

### 2.1 Usuarios y roles

| Rol | Necesidades clave | Dispositivo típico |
|---|---|---|
| Super Admin | Crear y suspender empresas, soporte, ver consumo | Web (PC) |
| Dueño | Saber cuánto vendió y cobró, controlar precios, ver la agenda, revisar la calidad con fotos | Web y celular |
| Oficina | Responder prospectos rápido, cotizar, agendar, facturar | Web (PC) |
| Técnico | Ver sus trabajos del día, la dirección y las notas de acceso, tomar fotos y cerrar el trabajo | Celular (en exteriores, con guantes y sol) |
| Cliente final | Pedir cotización, aprobarla, ver fecha y estado del servicio, pagar | Celular (enlace por correo) |

### 2.2 Restricciones
- **R-01** Stack: .NET 10 LTS, PostgreSQL 18, Angular 22 (+ Ionic/Capacitor 8 en Fase 3). Mismo stack que `car-proyect`.
- **R-02** Monorepo con backend y frontend separados.
- **R-03** Interfaz en **inglés (EE. UU.)** por defecto, con **español** disponible por usuario (muchos técnicos son hispanohablantes). Moneda USD. Unidades imperiales (pie, pie², galón). Zona horaria por empresa.
- **R-04** Hosting inicial en un VPS en EE. UU. compartido con `car-proyect` (≈ US$12–20/mes en total).
- **R-05** Ningún dato de tarjeta pasa por nuestros servidores (solo tokens de Stripe).
- **R-06** Ningún SMS sale sin consentimiento registrado y sin registro 10DLC aprobado de la empresa.

### 2.3 Supuestos
- **S-01** La piloto tiene celular con datos para sus técnicos (la cobertura puede fallar en sitio).
- **S-02** La piloto entrega su lista de clientes en Excel o CSV, o la exporta de su herramienta actual.
- **S-03** La piloto tiene o creará un perfil de Google Business Profile para recibir reseñas.

---

## 3. Requisitos funcionales

> Formato: **ID**, requisito, prioridad (MoSCoW) y fase. Fases en [02-arquitectura-y-src.md](02-arquitectura-y-src.md#7-hoja-de-ruta).

### 3.1 Plataforma (PLT), reutilizada de `car-proyect`

| ID | Requisito | Prior. | Fase |
|---|---|---|---|
| RF-PLT-01 | El Super Admin crea una empresa con nombre, plan, zona horaria, estado (EE. UU.), datos de contacto y el usuario Dueño. | M | 0 |
| RF-PLT-02 | El Super Admin suspende y reactiva empresas; suspendida, nadie inicia sesión y los datos se conservan. | M | 0 |
| RF-PLT-03 | Inicio de sesión con correo y contraseña; token de acceso corto y token de renovación; bloqueo tras 5 intentos fallidos. | M | 0 |
| RF-PLT-04 | Invitación de usuarios por correo con enlace de un solo uso; recuperación de contraseña por correo. | M | 0 |
| RF-PLT-05 | Roles base DUEÑO, OFICINA y TÉCNICO con permisos predefinidos. | M | 0 |
| RF-PLT-06 | Cada usuario elige idioma (inglés o español). | M | 1 |
| RF-PLT-07 | Registro de empresas por autoservicio con prueba gratuita y cobro de suscripción. | S | 4 |
| RF-PLT-08 | Autenticación en dos pasos para Super Admin y Dueño. | S | 4 |

### 3.2 Clientes y propiedades (CRM)

| ID | Requisito | Prior. | Fase |
|---|---|---|---|
| RF-CRM-01 | Crear clientes (persona o empresa) con nombre, correos, teléfonos, dirección de facturación, etiquetas y fuente (referido, Google, sitio web, puerta a puerta…). | M | 1 |
| RF-CRM-02 | Crear propiedades con dirección validada y geocodificada (latitud y longitud), tipo (residencial o comercial) y número de pisos. | M | 1 |
| RF-CRM-03 | Vincular una propiedad con uno o varios clientes con un rol (dueño, administrador, inquilino) y marcar a quién se factura. | M | 1 |
| RF-CRM-04 | Ficha técnica de la propiedad: superficies con medidas y material (concreto, vinilo, ladrillo, estuco, madera, techo de asfalto…), notas de acceso (código de portón, mascotas, llave de agua), fotos de referencia. | M | 1 |
| RF-CRM-05 | Historial de la propiedad: cotizaciones, trabajos, visitas con fotos, facturas y notas, en orden cronológico. | M | 1 |
| RF-CRM-06 | Búsqueda rápida por nombre, teléfono, correo o dirección. | M | 1 |
| RF-CRM-07 | Importar clientes y propiedades desde Excel/CSV con vista previa, detección de duplicados y bandeja de filas con errores. | M | 1 |
| RF-CRM-08 | Las notas de acceso sensibles (códigos) solo se muestran al técnico asignado y el día de la visita. | S | 1 |
| RF-CRM-09 | Exportar clientes a CSV. Atender solicitudes de acceso y de borrado de datos de un cliente (CCPA). | S | 2 |
| RF-CRM-10 | Mapa de clientes y propiedades con filtros (servicio, última visita, etiqueta). | C | 2 |

### 3.3 Presencia web y prospectos (WEB)

| ID | Requisito | Prior. | Fase |
|---|---|---|---|
| RF-WEB-01 | Cada empresa tiene una **página pública** (`<empresa>.<dominio-del-producto>` o su propio dominio) con logo, descripción, servicios, zona de cobertura, galería de antes y después y datos de contacto. | M | 1 |
| RF-WEB-02 | Formulario público de **solicitud de cotización**: nombre, contacto, dirección, servicios de interés, fotos opcionales y preferencia de fecha. Crea un **prospecto** y avisa a la oficina por correo. | M | 1 |
| RF-WEB-03 | El formulario incluye las casillas de consentimiento de contacto (correo y SMS por separado), con el texto legal exacto que se guarda en `consentimientos`. | M | 1 |
| RF-WEB-04 | **Widget embebible** (una línea de código) para poner el formulario en el sitio propio de la empresa. | S | 1 |
| RF-WEB-05 | Protección del formulario contra spam (Cloudflare Turnstile y límite de envíos). | M | 1 |
| RF-WEB-06 | Página optimizada para SEO local: título y descripción por servicio y ciudad, datos estructurados `LocalBusiness`, carga rápida, buena puntuación en Lighthouse. | S | 1 |
| RF-WEB-07 | Bandeja de prospectos con estados (nuevo, contactado, cotizado, ganado, perdido) y motivo de pérdida. | M | 1 |
| RF-WEB-08 | Convertir un prospecto en cliente + propiedad + borrador de cotización con un clic. | M | 1 |
| RF-WEB-09 | Galería de antes y después alimentada desde las fotos de trabajos, solo las que el Dueño marca como públicas. | S | 2 |
| RF-WEB-10 | Cotización instantánea en línea a partir del Price Book (servicios con precio fijo o por medida declarada). | C | 3 |
| RF-WEB-11 | Página de **marketing del propio SaaS** (producto, precios, registro). | S | 4 |

### 3.4 Price Book (PRC)

| ID | Requisito | Prior. | Fase |
|---|---|---|---|
| RF-PRC-01 | Catálogo de servicios con nombre, descripción para el cliente, unidad de cobro (fijo, pie², pie lineal, por ventana, por piso, por hora) y precio por unidad. | M | 1 |
| RF-PRC-02 | Modificadores de precio: por material, por grado de suciedad, por altura o pisos, y cargo mínimo por servicio. | M | 1 |
| RF-PRC-03 | Paquetes (varios servicios con precio conjunto). | S | 1 |
| RF-PRC-04 | Tasas de impuesto sobre ventas configurables por empresa y por servicio (gravado o no). | M | 1 |
| RF-PRC-05 | Costo estimado por servicio (químicos, horas-hombre) para calcular el margen. | S | 2 |
| RF-PRC-06 | Plantilla inicial del Price Book para empresas nuevas (servicios típicos del sector). | S | 1 |

### 3.5 Cotizaciones (EST)

| ID | Requisito | Prior. | Fase |
|---|---|---|---|
| RF-EST-01 | Crear una cotización para una propiedad con líneas del Price Book (cantidad × precio, modificadores, descuentos) y líneas libres. | M | 1 |
| RF-EST-02 | Cotización con **opciones** (ej. Básica / Recomendada / Premium) y **adicionales** opcionales que el cliente puede marcar. | M | 1 |
| RF-EST-03 | Enviar la cotización por correo con un **enlace seguro** (sin contraseña, con vencimiento) a una página donde el cliente ve el detalle, elige opción y adicionales, y **aprueba con firma** (nombre escrito + casilla + fecha, IP y user-agent). | M | 1 |
| RF-EST-04 | PDF de la cotización con el logo de la empresa. | M | 1 |
| RF-EST-05 | Estados: borrador, enviada, vista, aprobada, rechazada, vencida. Aviso a la oficina cuando el cliente la abre o la aprueba. | M | 1 |
| RF-EST-06 | Al aprobarse, crear el trabajo con las líneas elegidas. | M | 1 |
| RF-EST-07 | Seguimiento automático por correo de cotizaciones sin respuesta (configurable, ej. a los 3 y 7 días). | S | 2 |
| RF-EST-08 | Depósito en línea al aprobar (porcentaje o monto fijo). | S | 2 |
| RF-EST-09 | Crear cotizaciones desde el celular en sitio (vista móvil). | M | 1 |

### 3.6 Trabajos y agenda (JOB)

| ID | Requisito | Prior. | Fase |
|---|---|---|---|
| RF-JOB-01 | Trabajo único o **recurrente** (cada N semanas o meses, o fechas fijas), con sus líneas, instrucciones y checklist. | M | 1 |
| RF-JOB-02 | Cada trabajo genera **visitas**; cada visita tiene fecha, ventana horaria, duración estimada y cuadrilla asignada. | M | 1 |
| RF-JOB-03 | **Agenda** por día y semana (vista calendario y vista por cuadrilla) con arrastrar y soltar para reprogramar o reasignar. | M | 1 |
| RF-JOB-04 | Mapa del día con las visitas de cada cuadrilla, en orden. | S | 1 |
| RF-JOB-05 | Reprogramación masiva por clima: elegir un día y mover todas sus visitas (o las de ciertos servicios) a otra fecha, notificando a los clientes. | S | 2 |
| RF-JOB-06 | Confirmación de cita y recordatorio al cliente por correo (y SMS en Fase 2) el día anterior. | M | 1 |
| RF-JOB-07 | Aviso "en camino" (On-My-Way) con hora estimada, enviado por el técnico con un toque. | S | 2 |
| RF-JOB-08 | Estados de la visita: programada, en camino, en curso, terminada, cancelada, reprogramada. | M | 1 |
| RF-JOB-09 | Optimización automática del orden de visitas. | C | 3 |

### 3.7 Ejecución en campo (FLD)

| ID | Requisito | Prior. | Fase |
|---|---|---|---|
| RF-FLD-01 | El técnico ve **solo sus visitas del día** con dirección (abre Google Maps o Apple Maps), contacto, notas de acceso e instrucciones. | M | 1 |
| RF-FLD-02 | Iniciar y terminar la visita registra hora y ubicación. | M | 1 |
| RF-FLD-03 | **Fotos de antes y después** desde la cámara, con fecha, hora y GPS, etiquetadas por superficie. Las fotos de "antes" son obligatorias para poder iniciar (configurable). | M | 1 |
| RF-FLD-04 | Marcar **daños preexistentes** con foto y nota antes de empezar. | M | 1 |
| RF-FLD-05 | **Checklist** de seguridad y de ejecución por servicio (plantillas de la empresa). Ítems obligatorios bloquean el cierre. | M | 1 |
| RF-FLD-06 | **Cola local**: si no hay señal, fotos y formularios se guardan en el celular y se suben solos al volver la conexión, con indicador visible de pendientes. | M | 1 |
| RF-FLD-07 | Firma del cliente en pantalla al terminar (opcional por servicio). | S | 1 |
| RF-FLD-08 | Agregar servicios extra en sitio (del Price Book) con aprobación del cliente. | S | 2 |
| RF-FLD-09 | Registro de químicos usados (producto, dilución, galones) para el costeo; calculadora de dilución. | C | 3 |
| RF-FLD-10 | Visor de hojas SDS disponible sin conexión. | C | 3 |
| RF-FLD-11 | Bitácora ambiental para trabajos comerciales (contención, galones recuperados, pH, punto de descarga) y certificado PDF. | C | 3 |

### 3.8 Facturación y pagos (INV)

| ID | Requisito | Prior. | Fase |
|---|---|---|---|
| RF-INV-01 | Crear la factura desde la visita terminada (o desde el trabajo), descontando el depósito si lo hubo. | M | 1 |
| RF-INV-02 | Enviar la factura por correo con enlace seguro y PDF. | M | 1 |
| RF-INV-03 | Registrar pagos manuales (efectivo, cheque, Zelle, Venmo, tarjeta en otra terminal) con fecha y referencia. Pagos parciales. | M | 1 |
| RF-INV-04 | Estados: borrador, enviada, vista, pagada parcialmente, pagada, vencida, anulada. | M | 1 |
| RF-INV-05 | **Pago en línea** con tarjeta o ACH desde el enlace de la factura (Stripe Connect; el dinero va directo a la cuenta Stripe de la empresa). | M | 2 |
| RF-INV-06 | Tarjeta guardada (tokenizada) para cobro automático de trabajos recurrentes, con autorización del cliente. | S | 2 |
| RF-INV-07 | Recordatorios automáticos de facturas vencidas. | S | 2 |
| RF-INV-08 | Cobro presencial (Tap to Pay / terminal) desde el celular. | C | 3 |
| RF-INV-09 | Exportación a QuickBooks Online. | C | 4 |

### 3.9 Comunicaciones y consentimientos (COM)

| ID | Requisito | Prior. | Fase |
|---|---|---|---|
| RF-COM-01 | Correos transaccionales con la marca de la empresa (cotización, confirmación, recordatorio, factura, recibo), enviados desde el dominio del producto con *reply-to* de la empresa. | M | 1 |
| RF-COM-02 | Tabla **inalterable** de consentimientos: cliente, canal (correo, SMS), tipo (transaccional, marketing), texto legal mostrado, fecha, IP, origen. Las revocaciones son registros nuevos, nunca se borra ni edita. | M | 1 |
| RF-COM-03 | Registro 10DLC guiado por empresa (marca con EIN y campaña) a través de la cuenta ISV de Twilio. | M | 2 |
| RF-COM-04 | SMS transaccionales solo con consentimiento vigente, 10DLC aprobado y dentro de 8:00–21:00 **hora del destinatario**; si no, se encolan o se omiten con motivo. | M | 2 |
| RF-COM-05 | Respuestas STOP, UNSUBSCRIBE, CANCEL, END, QUIT revocan el consentimiento al instante; HELP responde con la información de la empresa. | M | 2 |
| RF-COM-06 | Bandeja de conversación SMS bidireccional con el cliente. | S | 3 |
| RF-COM-07 | Solicitud de reseña en Google Business Profile tras el pago (una por cliente cada X meses). | S | 2 |
| RF-COM-08 | Todo mensaje enviado queda registrado con su estado (enviado, entregado, fallido). | M | 1 |

### 3.10 Reportes (REP)

| ID | Requisito | Prior. | Fase |
|---|---|---|---|
| RF-REP-01 | Panel del Dueño: ingresos facturados y cobrados del mes, cotizaciones enviadas y tasa de cierre, trabajos de la semana, cuentas por cobrar. | M | 1 |
| RF-REP-02 | Ventas por servicio, por fuente de prospecto y por cuadrilla. | S | 2 |
| RF-REP-03 | Margen por trabajo (precio − costo estimado de químicos y horas reales). | S | 2 |
| RF-REP-04 | Clientes recurrentes que no han vuelto a agendar (retención). | C | 3 |

### 3.11 Auditoría (AUD)

| ID | Requisito | Prior. | Fase |
|---|---|---|---|
| RF-AUD-01 | Registro de quién creó, cambió o anuló cotizaciones, trabajos, facturas, pagos y precios. | M | 1 |
| RF-AUD-02 | Las acciones del Super Admin dentro de una empresa (modo soporte) quedan auditadas con su identidad. | S | 2 |

---

## 4. Reglas de negocio

| ID | Regla |
|---|---|
| RN-01 | El precio de una línea = cantidad × precio unitario × modificadores, con el **cargo mínimo** del servicio como piso. |
| RN-02 | Una cotización aprobada se **congela**: cambios posteriores crean una nueva versión que el cliente debe aprobar. |
| RN-03 | Las fotos de campo y la firma no se pueden borrar ni editar por usuarios de la empresa; solo ocultar de la galería pública. Son evidencia. |
| RN-04 | La hora y el GPS de una foto se toman del dispositivo al capturarla; si la foto se sube después (cola local), se conserva la hora de captura y se guarda también la de subida. |
| RN-05 | Un SMS de marketing exige consentimiento **escrito** (PEWC) separado del transaccional. |
| RN-06 | Las horas permitidas de envío (8:00–21:00) se calculan con la zona horaria de la **propiedad** del destinatario; si no se conoce, con la de la empresa. |
| RN-07 | Una factura pagada no se edita; se anula y se emite otra, y ambas quedan en el historial. |
| RN-08 | Los enlaces del cliente (cotización, factura, portal) son tokens aleatorios de un solo propósito con vencimiento; no exponen IDs internos. |
| RN-09 | Un técnico solo ve clientes y propiedades de sus visitas asignadas, y solo mientras estén vigentes. |

---

## 5. Requisitos no funcionales

| ID | Requisito |
|---|---|
| RNF-SEG-01 | Aislamiento entre empresas con filtro de EF Core **y** Row Level Security en PostgreSQL; pruebas automáticas que intentan cruzar datos y deben fallar (igual que `car-proyect`). |
| RNF-SEG-02 | HTTPS en todo (TLS 1.2+), contraseñas con hash moderno, secretos fuera del repositorio. |
| RNF-SEG-03 | Respaldos diarios de la base de datos fuera del servidor, cifrados, con prueba de restauración mensual. |
| RNF-SEG-04 | Las fotos se guardan en almacenamiento de objetos privado; se sirven con URLs firmadas de corta duración (salvo las marcadas públicas). |
| RNF-REN-01 | Páginas internas responden en < 500 ms (p95) con la carga del piloto. La página pública carga en < 2 s en 4G. |
| RNF-REN-02 | Las fotos se comprimen en el celular antes de subir (máx. ~1.600 px, calidad ~80 %). |
| RNF-USA-01 | La vista del técnico funciona con una mano, botones grandes, alto contraste para uso a pleno sol. |
| RNF-DIS-01 | Disponibilidad objetivo 99,5 % mensual en el piloto; monitor externo de caídas. |
| RNF-LEG-01 | Datos alojados en EE. UU. |
| RNF-MAN-01 | Migraciones de base de datos versionadas y automáticas en el despliegue. |

---

## 6. Flujo principal del MVP

```mermaid
flowchart LR
    A[Cliente llena formulario<br/>en la página pública] --> B[Prospecto]
    B --> C[Oficina crea cotización<br/>con opciones]
    C --> D[Cliente aprueba en línea<br/>y firma]
    D --> E[Trabajo + visitas<br/>en la agenda]
    E --> F[Técnico: fotos antes,<br/>checklist, fotos después]
    F --> G[Factura por correo]
    G --> H[Pago registrado<br/>o en línea en Fase 2]
    H --> I[Solicitud de reseña<br/>y próxima visita recurrente]
```

## 7. Criterios de aceptación del piloto (Fase 1)

1. La piloto importa su lista de clientes y encuentra cualquiera en menos de 5 segundos.
2. Un visitante de su página pública envía una solicitud y la oficina la recibe por correo en menos de 1 minuto.
3. La oficina crea y envía una cotización con tres opciones en menos de 5 minutos; el cliente la aprueba desde el celular.
4. Un técnico sin señal toma fotos de antes y después, cierra la visita y todo se sube solo al recuperar la conexión.
5. La factura sale por correo el mismo día y el pago queda registrado.
6. Ninguna prueba automática logra leer datos de otra empresa.

## 8. Preguntas abiertas para el descubrimiento con la piloto

1. ¿En qué estado opera y qué servicios ofrece (presión, lavado suave, ventanas, canaletas, techos)?
2. ¿Cuántas cuadrillas y técnicos tiene? ¿Los técnicos prefieren inglés o español?
3. ¿Qué usa hoy (papel, Excel, Jobber, otra app)? ¿Puede exportar sus clientes?
4. ¿Clientes residenciales, comerciales o ambos? ¿Hay contratos recurrentes?
5. ¿Cómo cobra hoy (efectivo, Zelle, tarjeta)? ¿Pide depósito?
6. ¿Tiene sitio web y perfil de Google Business Profile? ¿Dominio propio?
7. ¿Cómo calcula hoy sus precios (por pie², por casa, a ojo)?
8. ¿Qué es lo que más tiempo le hace perder hoy?
