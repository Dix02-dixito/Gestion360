import { registerLocaleData } from '@angular/common';
import peru from '@angular/common/locales/es-PE';
import { provideHttpClient, withInterceptors, withXhr } from '@angular/common/http';
import { ApplicationConfig, LOCALE_ID, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter, withInMemoryScrolling } from '@angular/router';
import { provideLucideConfig } from '@lucide/angular';
import { origenApi } from '@entornos/environment';
import { provideApi } from './nucleo/api/provide-api';
import { interceptorErrores } from './nucleo/autenticacion/interceptor-errores';
import { interceptorJwt } from './nucleo/autenticacion/interceptor-jwt';
import { rutas } from './app.routes';
registerLocaleData(peru);
export const configuracion: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    { provide: LOCALE_ID, useValue: 'es-PE' },
    provideLucideConfig({ size: 18, strokeWidth: 1.75 }),
    provideHttpClient(withXhr(), withInterceptors([interceptorErrores, interceptorJwt])),
    provideApi({ basePath: origenApi }),
    provideRouter(rutas, withInMemoryScrolling({ scrollPositionRestoration: 'enabled' })),
  ],
};
