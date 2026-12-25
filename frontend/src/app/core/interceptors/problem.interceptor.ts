import {
  HttpContext,
  HttpContextToken,
  HttpErrorResponse,
  HttpInterceptorFn,
} from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { ApiProblemError, type ApiProblem } from '../contracts/problem';
import { SessionService } from '../session/session.service';

export type ErrorHandlingPolicy = 'global' | 'inline';

/** Default `global` keeps today's error-page navigation for calls that never opt in. */
export const ERROR_HANDLING = new HttpContextToken<ErrorHandlingPolicy>(() => 'global');

export function inlineErrorContext(): HttpContext {
  return new HttpContext().set(ERROR_HANDLING, 'inline');
}

export function navigateUnhandledProblem(router: Router, error: unknown): void {
  if (!(error instanceof ApiProblemError)) {
    return;
  }
  const kind = kindFor(error.problem);
  if (kind) {
    void router.navigate(['/error', kind]);
  }
}

export const problemInterceptor: HttpInterceptorFn = (req, next) => {
  const router = inject(Router);
  const session = inject(SessionService);

  return next(req).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse)) {
        return throwError(() => error);
      }

      const problem = toProblem(error);
      const apiError = new ApiProblemError(problem);

      // AUTH_REQUIRED = expired/missing session. INVALID_CREDENTIALS stays on the sign-in form.
      if (problem.code === 'AUTH_REQUIRED') {
        session.clear();
        void router.navigate(['/sign-in'], { queryParams: { expired: '1' } });
        return throwError(() => apiError);
      }

      if (problem.status === 401 && problem.code !== 'INVALID_CREDENTIALS') {
        session.clear();
        void router.navigate(['/sign-in'], { queryParams: { expired: '1' } });
        return throwError(() => apiError);
      }

      if (req.context.get(ERROR_HANDLING) !== 'inline') {
        const kind = kindFor(problem);
        if (kind) {
          void router.navigate(['/error', kind]);
        }
      }

      return throwError(() => apiError);
    }),
  );
};

function toProblem(error: HttpErrorResponse): ApiProblem {
  const body = error.error;
  if (body && typeof body === 'object' && 'status' in body) {
    return body as ApiProblem;
  }
  return {
    status: error.status,
    title: error.statusText,
    detail: typeof body === 'string' ? body : undefined,
  };
}

function kindFor(problem: ApiProblem): string | null {
  switch (problem.code) {
    case 'ROLE_NOT_ALLOWED':
      return 'wrong-role';
    case 'REPORT_NOT_AVAILABLE':
      return 'report-not-available';
    case 'CSRF_INVALID':
      return 'request-not-verified';
    case 'PAGE_NOT_FOUND':
    case 'REPORT_NOT_FOUND':
    case 'TRACKING_NOT_FOUND':
      return problem.code === 'PAGE_NOT_FOUND' ? 'page-not-found' : 'report-missing';
    case 'STATUS_CONFLICT':
    case 'ASSIGN_STATUS_CONFLICT':
    case 'REJECT_STATUS_CONFLICT':
      return 'status-conflict';
    case 'VALIDATION_FAILED':
    case 'INVALID_CREDENTIALS':
      return null; // stay on form
    case 'PAYLOAD_TOO_LARGE':
    case 'PHOTO_TOO_LARGE':
      return 'upload-too-large';
    case 'SERVICE_UNAVAILABLE':
      return 'service-unavailable';
    default:
      if (problem.status === 500 || problem.status === 503) {
        return problem.status === 503 ? 'service-unavailable' : 'other-failure';
      }
      if (problem.status === 404) {
        return 'page-not-found';
      }
      if (problem.status === 409) {
        return 'status-conflict';
      }
      if (problem.status === 413) {
        return 'upload-too-large';
      }
      return null;
  }
}
