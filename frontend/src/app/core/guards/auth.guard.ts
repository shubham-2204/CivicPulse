import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SessionService } from '../session/session.service';

/** Usability-only; server enforces every rule (TRD §7.2). */
export const authGuard: CanActivateFn = () => {
  const session = inject(SessionService);
  const router = inject(Router);

  if (session.authenticated()) {
    return true;
  }

  if (session.sessionExpired()) {
    return router.createUrlTree(['/sign-in'], { queryParams: { expired: '1' } });
  }

  return router.createUrlTree(['/sign-in']);
};
