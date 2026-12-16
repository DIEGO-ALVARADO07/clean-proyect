import { registerLocaleData } from '@angular/common';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import localeEs from '@angular/common/locales/es';
import {
  ApplicationConfig,
  inject,
  isDevMode,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
} from '@angular/core';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { provideServiceWorker } from '@angular/service-worker';
import Aura from '@primeuix/themes/aura';
import { ConfirmationService, MessageService } from 'primeng/api';
import { providePrimeNG } from 'primeng/config';
import { routes } from './app.routes';
import { Sesion, interceptorSesion } from './core/auth/sesion';
import { Traductor } from './core/i18n/traductor';
import { LICENCIA_PRIMENG } from './core/licencia.generada';

// Formatos de fecha y número en español además del inglés por defecto (en-US).
registerLocaleData(localeEs, 'es');

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes, withComponentInputBinding()),
    provideHttpClient(withInterceptors([interceptorSesion])),
    providePrimeNG({
      theme: { preset: Aura, options: { darkModeSelector: false } },
      // Clave de PrimeUI inyectada al compilar (scripts/licencia.mjs); nunca escrita en el código.
      license: LICENCIA_PRIMENG || undefined,
    }),
    MessageService,
    ConfirmationService,
    // Antes de mostrar la primera pantalla: idioma del documento y sesión guardada (si la hay).
    provideAppInitializer(() => {
      const traductor = inject(Traductor);
      traductor.usar(traductor.idioma());
      return inject(Sesion).restaurar();
    }),
    provideServiceWorker('ngsw-worker.js', {
      enabled: !isDevMode(),
      registrationStrategy: 'registerWhenStable:30000',
    }),
  ],
};
