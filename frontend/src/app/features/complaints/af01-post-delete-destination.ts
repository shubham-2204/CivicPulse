import type { Router } from '@angular/router';

/**
 * AF-01 post-delete destination, decided by the owner under OD-3 (TRD §33.7).
 * After a successful delete from SCR-06 the citizen lands on SCR-07 Active tab
 * with the existing deleted notice. A failed delete never navigates.
 */
export const Af01PostDeleteDestination = {
  path: '/reports',
  query: { tab: 'active', notice: 'deleted' },
} as const;

/** Navigate after a successful delete only. */
export function navigateAfterSuccessfulDelete(router: Router): Promise<boolean> {
  return router.navigate([Af01PostDeleteDestination.path], {
    queryParams: { ...Af01PostDeleteDestination.query },
  });
}
