# Documentación del proyecto

SaaS multiempresa de **gestión de servicios en campo para empresas de limpieza de exteriores en EE. UU.** (lavado a presión, lavado suave, ventanas y canaletas). Cliente piloto: una empresa de limpieza de exteriores en EE. UU.

> Estado: **Fase 0 del backend lista** (2026-12-14): Plataforma adaptada de `car-proyect`, 23 pruebas de integración en verde, imágenes Docker y configuración del VPS probadas en local. Pendiente de la Fase 0: frontend base y despliegue en el VPS real.

| # | Documento | Contenido |
|---|---|---|
| 1 | [SRS: especificación de requisitos](01-SRS-especificacion-requisitos.md) | Alcance, roles, requisitos por módulo con prioridad y fase, reglas de negocio, requisitos no funcionales, criterios de aceptación del piloto y preguntas para el descubrimiento. |
| 2 | [Arquitectura, hosting y estructura src](02-arquitectura-y-src.md) | Stack, módulos, multitenancy, fotos de campo, **hosting en VPS compartido con `car-proyect`**, seguridad y hoja de ruta. |
| 3 | [Modelo de datos (MER)](03-modelo-de-datos.md) | Entidades por módulo y decisiones de diseño. |
| 4 | [Vigilancia tecnológica](04-vigilancia-tecnologica.md) | Análisis y decisiones (Parte A) + documento base recibido (Parte B). |

## Decisiones clave

- **SaaS para revender** (D-01): la piloto es el primer cliente, no el único.
- **Mismo stack y patrón que `car-proyect`**: monolito modular .NET 10, PostgreSQL 18 con RLS, Angular 22. Se reutiliza el módulo Plataforma.
- **Centrado en la propiedad**: la dirección conserva su historial aunque cambien los clientes.
- **Presencia web incluida**: página pública por empresa, formulario de cotización, widget embebible y bandeja de prospectos.
- **PWA con cola local** de fotos en el MVP; app nativa y offline completo en Fase 3.
- **Correo en Fase 1; SMS en Fase 2**, solo con consentimiento registrado y 10DLC aprobado.
- **Pagos manuales en Fase 1; Stripe Connect en Fase 2** (requiere resolver la cuenta de plataforma, probablemente una LLC en EE. UU.).
- **Hosting**: un VPS OVHcloud en Virginia compartido con `car-proyect` (≈ US$12–20/mes en total), con respaldos fuera del servidor.
- Interfaz en inglés y español; USD; unidades imperiales.
- **Angular Material (MIT)** como librería de componentes, igual que car-proyect (D-02): PrimeNG 22 exige licencia PrimeUI.
- Nombre del producto: pendiente.
