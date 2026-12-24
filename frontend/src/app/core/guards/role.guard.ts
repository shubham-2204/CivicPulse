import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SessionService } from '../session/session.service';

export type GuardRole = 'CITIZEN' | 'OFFICER' | 'ADMINISTRATOR';

/** Usability-only role gate; wrong role → SCR-17 wrong-role (TRD §7.2). */
export function roleGuard(required: GuardRole): CanActivateFn {
  return () => {
    const session = inject(SessionService);
    const router = inject(Router);

    if (!session.authenticated()) {
      if (session.sessionExpired()) {
        return router.createUrlTree(['/sign-in'], { queryParams: { expired: '1' } });
      }
      return router.createUrlTree(['/sign-in']);
    }

    const role = session.user()?.role;
    if (role === required) {
      return true;
    }

    return router.createUrlTree(['/error', 'wrong-role']);
  };
}
