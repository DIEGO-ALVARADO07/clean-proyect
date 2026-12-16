# App web (Angular 22 PWA)

App de oficina y técnicos de clean-proyect. Cómo ejecutarla, probarla y qué pantallas tiene: ver la sección **Frontend** del [README principal](../README.md#frontend).

```
src/app/
├── core/
│   ├── api/modelos.ts      Contratos de la API (a mano por ahora; luego generados desde OpenAPI)
│   ├── auth/sesion.ts      Sesión, interceptor con renovación automática y guards
│   └── i18n/               Textos en inglés y español, traductor y pipe "t"
├── layout/                 Barra superior y selector de idioma
└── features/               auth (login, aceptar invitación), inicio, usuarios, super-admin
```
