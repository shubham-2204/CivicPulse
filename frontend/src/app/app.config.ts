import {
  ApplicationConfig,
  APP_INITIALIZER,
  isDevMode,
  provideBrowserGlobalErrorListeners,
  provideZonelessChangeDetection,
} from '@angular/core';
import { provideHttpClient, withInterceptors, withXsrfConfiguration } from '@angular/common/http';
import { provideRouter, withInMemoryScrolling } from '@angular/router';
import { provideTransloco } from '@jsverse/transloco';
import { routes } from './app.routes';
import { CivicPulseTranslocoLoader } from './core/i18n/transloco-loader';
import { csrfRetryInterceptor } from './core/interceptors/csrf-retry.interceptor';
import { problemInterceptor } from './core/interceptors/problem.interceptor';
import { PreferenceService } from './core/preferences/preference.service';
import { SessionService } from './core/session/session.service';

function bootstrapPreferencesAndSession(
  preferences: PreferenceService,
  session: SessionService,
): () => Promise<void> {
  return async () => {
    preferences.bootstrap();
    try {
      await session.refresh();
    } catch {
      // API may be offline during frontend-only work; preferences still apply.
    }
  };
}

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideZonelessChangeDetection(),
    provideRouter(
      routes,
      withInMemoryScrolling({ anchorScrolling: 'enabled', scrollPositionRestoration: 'enabled' }),
    ),
    provideHttpClient(
      // CSRF retry must sit inside problem mapping so it still sees HttpErrorResponse.
      withInterceptors([problemInterceptor, csrfRetryInterceptor]),
      withXsrfConfiguration({
        cookieName: 'XSRF-TOKEN',
        headerName: 'X-XSRF-TOKEN',
      }),
    ),
    provideTransloco({
      config: {
        availableLangs: ['en', 'hi'],
        defaultLang: 'en',
        fallbackLang: 'en',
        reRenderOnLangChange: true,
        prodMode: !isDevMode(),
        missingHandler: {
          logMissingKey: isDevMode(),
          useFallbackTranslation: true,
          allowEmpty: false,
        },
      },
      loader: CivicPulseTranslocoLoader,
    }),
    {
      provide: APP_INITIALIZER,
      multi: true,
      useFactory: bootstrapPreferencesAndSession,
      deps: [PreferenceService, SessionService],
    },
  ],
};
