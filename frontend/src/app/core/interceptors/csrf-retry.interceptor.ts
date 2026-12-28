import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, switchMap, throwError } from 'rxjs';
import { ApiClient } from '../api/api-client';
import { CookieProbe } from '../preferences/cookie-probe';
import type { ApiProblem } from '../contracts/problem';

const RETRIED = 'X-CP-CSRF-Retry';

export const csrfRetryInterceptor: HttpInterceptorFn = (req, next) => {
  const api = inject(ApiClient);
  const cookies = inject(CookieProbe);

  if (req.headers.has(RETRIED) || req.method === 'GET' || req.method === 'HEAD') {
    return next(req);
  }

  return next(req).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse) || !isCsrfInvalid(error)) {
        return throwError(() => error);
      }

      return api.getSession().pipe(
        switchMap(() => {
          cookies.probe();
          const retry = req.clone({
            setHeaders: { [RETRIED]: '1' },
          });
          return next(retry);
        }),
        catchError((retryError: unknown) => throwError(() => retryError)),
      );
    }),
  );
};

function isCsrfInvalid(error: HttpErrorResponse): boolean {
  const body = error.error as ApiProblem | null;
  return error.status === 403 && body?.code === 'CSRF_INVALID';
}
