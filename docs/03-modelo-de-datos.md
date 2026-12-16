# Modelo de datos inicial (MER)

**Versión:** 0.1 · **Fecha:** 2026-12-14 · Base: [SRS](01-SRS-especificacion-requisitos.md) y [arquitectura](02-arquitectura-y-src.md).

> Borrador de las fases 0 a 2. Se refina con el descubrimiento de la piloto antes de escribir el esquema SQL (`docs/database/01_schema.sql`).

## Convenciones

- Tablas en español, en plural y `snake_case`, como en `car-proyect`.
- Toda tabla de empresa tiene `tenant_id uuid not null` con llave foránea a `tenants` y política RLS `p_tenant`. Se omite en los diagramas para que se lean mejor.
- Llaves primarias `id uuid` (UUIDv7 generado en la aplicación).
- Columnas de control: `creado_en`, `creado_por`, `actualizado_en`, `actualizado_por`, `eliminado_en` (borrado lógico donde aplique).
- Dinero en `numeric(14,2)`; medidas en `numeric(12,2)` con su unidad; fechas y horas en `timestamptz` (UTC).
- Las tablas de **evidencia** (`fotos_visita`, `firmas`, `consentimientos`, `mensajes_enviados`) solo admiten `INSERT`: el usuario de la aplicación no tiene permiso de `UPDATE` ni `DELETE` sobre ellas.

---

## 1. Plataforma (copiado de `car-proyect`)

Implementado en la Fase 0 (migraciones `Inicial` y `RowLevelSecurity` del módulo Plataforma): `planes`, `tenants`, `usuarios`, `roles`, `permisos`, `rol_permisos`, `usuario_roles`, `refresh_tokens`, `invitaciones`, `consecutivos` y `auditoria`.
Cambios frente a `car-proyect`: `tenants` suma `ein`, `estado_eeuu` (char 2), `idioma_defecto` y usa `America/New_York` y `USD` por defecto, sin plantilla de industria; `usuarios` suma `idioma` (`en`/`es`) y quita el tope de descuento; `consecutivos` es por empresa (sin sucursal) para cotizaciones, trabajos y facturas. Se quitan `sucursales`, `plantillas_industria`, `valores_uvt`, `tasas_usura` y `configuraciones_empresa`, que no aplican.

## 2. Clientes y propiedades

```mermaid
erDiagram
    clientes ||--o{ contactos_cliente : tiene
    clientes ||--o{ clientes_propiedades : "se vincula"
    propiedades ||--o{ clientes_propiedades : "se vincula"
    propiedades ||--o{ superficies : tiene
    propiedades ||--o{ notas_propiedad : tiene

    clientes {
        uuid id
        text tipo "persona | empresa"
        text nombre
        text empresa
        text fuente "web, referido, google, puerta..."
        text direccion_facturacion
        uuid prospecto_origen_id
    }
    contactos_cliente {
        uuid id
        uuid cliente_id
        text canal "correo | telefono"
        text valor
        bool principal
        bool admite_sms
    }
    propiedades {
        uuid id
        text direccion
        text ciudad
        char2 estado
        text codigo_postal
        numeric latitud
        numeric longitud
        text place_id "Google"
        text tipo "residencial | comercial"
        int pisos
        text zona_horaria
    }
    clientes_propiedades {
        uuid cliente_id
        uuid propiedad_id
        text rol "dueno | administrador | inquilino"
        bool facturar_a
    }
    superficies {
        uuid id
        uuid propiedad_id
        text tipo "entrada, fachada, techo, terraza, ventanas..."
        text material "concreto, vinilo, ladrillo, estuco, madera..."
        numeric medida
        text unidad "pie2 | pie_lineal | unidad"
    }
    notas_propiedad {
        uuid id
        uuid propiedad_id
        text tipo "acceso | mascota | agua | general"
        text texto
        bool sensible
    }
```

| Tabla | Propósito |
|---|---|
| `clientes` | Quien contrata. Persona o empresa. |
| `contactos_cliente` | Correos y teléfonos; `admite_sms` es solo una preferencia, el permiso legal está en `consentimientos`. |
| `propiedades` | Centro del modelo: la dirección física con su geocodificación y su zona horaria (para el horario permitido de SMS). |
| `clientes_propiedades` | Relación muchos a muchos con rol y a quién se factura. |
| `superficies` | Ficha técnica medida: alimenta el Price Book al cotizar. |
| `notas_propiedad` | Códigos de acceso, mascotas, llave de agua. `sensible` limita quién la ve (RF-CRM-08). |
| Etiquetas | Implementadas como columna `clientes.etiquetas text[]` con índice GIN en lugar de las tablas `etiquetas` y `clientes_etiquetas`: basta para filtrar y sugerir, y evita dos tablas más. Si luego necesitan color u orden, se vuelve tabla. |
| `importaciones`, `filas_importacion` | Importación de Excel/CSV con vista previa y bandeja de errores (patrón de `car-proyect`). |

## 3. Presencia web y prospectos

```mermaid
erDiagram
    sitios_publicos ||--o{ dominios_empresa : usa
    sitios_publicos ||--o{ fotos_galeria : muestra
    prospectos ||--o{ servicios_prospecto : pide
    prospectos }o--|| clientes : "se convierte en"

    sitios_publicos {
        uuid id
        text subdominio
        text titulo
        text descripcion
        jsonb secciones
        jsonb zonas_cobertura
        bool publicado
    }
    dominios_empresa {
        uuid id
        text host
        bool verificado
    }
    prospectos {
        uuid id
        text nombre
        text correo
        text telefono
        text direccion
        text mensaje
        text estado "nuevo, contactado, cotizado, ganado, perdido"
        text motivo_perdida
        text origen "pagina | widget | manual"
        uuid cliente_id
    }
```

`dominios_empresa.host` es único **globalmente** (sin RLS para la búsqueda inicial por host): es la tabla que Caddy consulta para emitir certificados de dominios propios.

## 4. Tarifas (Price Book)

```mermaid
erDiagram
    servicios ||--o{ modificadores_precio : admite
    paquetes ||--o{ paquetes_servicios : incluye
    servicios ||--o{ paquetes_servicios : "está en"
    servicios }o--|| tasas_impuesto : aplica

    servicios {
        uuid id
        text nombre
        text descripcion_cliente
        text unidad "fijo, pie2, pie_lineal, ventana, piso, hora"
        numeric precio_unitario
        numeric cargo_minimo
        numeric costo_estimado_unidad
        bool gravado
        text checklist_plantilla_id
    }
    modificadores_precio {
        uuid id
        uuid servicio_id
        text criterio "material, suciedad, pisos"
        text valor
        numeric factor
    }
    tasas_impuesto {
        uuid id
        text nombre
        numeric porcentaje
    }
```

## 5. Cotizaciones

```mermaid
erDiagram
    cotizaciones ||--o{ opciones_cotizacion : ofrece
    opciones_cotizacion ||--o{ lineas_cotizacion : contiene
    cotizaciones ||--o{ adicionales_cotizacion : ofrece
    cotizaciones ||--o| aprobaciones : recibe
    cotizaciones }o--|| propiedades : para
    cotizaciones }o--|| clientes : para

    cotizaciones {
        uuid id
        int numero
        int version
        text estado "borrador, enviada, vista, aprobada, rechazada, vencida"
        date vence_en
        numeric deposito_pct
        uuid opcion_elegida_id
    }
    opciones_cotizacion {
        uuid id
        text nombre "Basica, Recomendada, Premium"
        int orden
        numeric subtotal
        numeric impuesto
        numeric total
    }
    lineas_cotizacion {
        uuid id
        uuid servicio_id
        uuid superficie_id
        text descripcion
        numeric cantidad
        numeric precio_unitario
        numeric descuento
        numeric total
    }
    aprobaciones {
        uuid id
        text nombre_firmante
        timestamptz firmado_en
        inet ip
        text user_agent
        jsonb adicionales_elegidos
    }
```

`enlaces_cliente` (compartida por cotizaciones y facturas): `token_hash`, `proposito` (`ver_cotizacion`, `pagar_factura`), `entidad_id`, `vence_en`, `usado_en`.

## 6. Trabajos, visitas y campo

```mermaid
erDiagram
    trabajos ||--o{ lineas_trabajo : contiene
    trabajos ||--o| recurrencias : sigue
    trabajos ||--o{ visitas : genera
    visitas }o--o| cuadrillas : asignada
    cuadrillas ||--o{ miembros_cuadrilla : tiene
    visitas ||--o{ fotos_visita : registra
    visitas ||--o{ respuestas_checklist : registra
    visitas ||--o{ danos_preexistentes : registra
    visitas ||--o| firmas : recibe
    visitas ||--o{ tiempos_visita : registra

    trabajos {
        uuid id
        int numero
        uuid cotizacion_id
        uuid propiedad_id
        uuid cliente_id
        text estado "activo, terminado, cancelado"
        text instrucciones
    }
    recurrencias {
        uuid id
        text regla "RRULE iCal"
        date desde
        date hasta
    }
    visitas {
        uuid id
        date fecha
        time ventana_inicio
        time ventana_fin
        int duracion_estimada_min
        int orden_en_ruta
        text estado "programada, en_camino, en_curso, terminada, cancelada"
    }
    fotos_visita {
        uuid id
        text momento "antes | despues | dano"
        text clave_r2
        timestamptz capturada_en
        timestamptz subida_en
        numeric latitud
        numeric longitud
        uuid superficie_id
        bool publica
    }
    tiempos_visita {
        uuid id
        uuid usuario_id
        text evento "en_camino, inicio, fin"
        timestamptz en
        numeric latitud
        numeric longitud
    }
```

Plantillas de checklist: `plantillas_checklist` e `items_checklist` (texto, obligatorio, orden); las respuestas guardan una copia del texto del ítem para que cambiar la plantilla no altere el historial.

## 7. Facturación y pagos

```mermaid
erDiagram
    facturas ||--o{ lineas_factura : contiene
    facturas ||--o{ pagos : recibe
    facturas }o--o| visitas : de
    facturas }o--|| trabajos : de
    clientes ||--o{ metodos_pago_guardados : autoriza

    facturas {
        uuid id
        int numero
        text estado "borrador, enviada, vista, pagada_parcial, pagada, vencida, anulada"
        date vence_en
        numeric subtotal
        numeric impuesto
        numeric deposito_aplicado
        numeric total
        numeric saldo
        uuid anula_a_id
    }
    pagos {
        uuid id
        text metodo "efectivo, cheque, zelle, venmo, tarjeta, ach"
        numeric monto
        timestamptz recibido_en
        text referencia
        text stripe_payment_intent_id
        text estado "confirmado, reembolsado, fallido"
    }
    metodos_pago_guardados {
        uuid id
        text stripe_payment_method_id
        text marca
        text ultimos4
        timestamptz autorizado_en
    }
```

Por empresa: `cuentas_stripe` (`stripe_account_id`, estado de verificación, comisión de la plataforma). **Nunca** se guardan números de tarjeta, solo identificadores de Stripe.

## 8. Comunicaciones y consentimientos

```mermaid
erDiagram
    clientes ||--o{ consentimientos : otorga
    clientes ||--o{ mensajes_enviados : recibe
    plantillas_mensaje ||--o{ mensajes_enviados : usa

    consentimientos {
        uuid id
        uuid cliente_id
        text canal "correo | sms"
        text tipo "transaccional | marketing"
        text accion "otorga | revoca"
        text texto_legal
        text origen "formulario_web, aprobacion, verbal, sms_stop"
        inet ip
        timestamptz en
    }
    mensajes_enviados {
        uuid id
        text canal
        text destino
        text evento
        text estado "encolado, enviado, entregado, fallido, omitido"
        text motivo_omision
        text proveedor_id
        timestamptz en
    }
    plantillas_mensaje {
        uuid id
        text evento
        text canal
        text idioma
        text asunto
        text cuerpo
    }
```

El consentimiento vigente de un cliente para un canal y tipo es **el último registro** de `consentimientos`; una revocación es un registro nuevo con `accion = revoca`. Por empresa: `registros_10dlc` (marca, campaña, estado en The Campaign Registry, número asignado).

## 9. Diagrama general

```mermaid
flowchart LR
    PR[prospectos] --> CL[clientes]
    CL --- CP[clientes_propiedades] --- PO[propiedades]
    PO --> SU[superficies]
    PO --> CO[cotizaciones]
    SV[servicios] --> CO
    CO --> TR[trabajos]
    TR --> VI[visitas]
    VI --> FO[fotos / checklist / firma]
    TR --> FA[facturas]
    FA --> PA[pagos]
    CL --> CS[consentimientos]
    CL --> ME[mensajes_enviados]
```
