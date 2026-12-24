import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { resolveSafePath } from '../navigation/safe-path';
import { SessionService } from '../session/session.service';

/** Signed-in callers leave register/sign-in for their landing path (PERM-06/07). */
export const visitorOnlyGuard: CanActivateFn = () => {
  const session = inject(SessionService);
  const router = inject(Router);

  if (!session.authenticated()) {
    return true;
  }

  return router.parseUrl(resolveSafePath(session.landingPath()));
};
