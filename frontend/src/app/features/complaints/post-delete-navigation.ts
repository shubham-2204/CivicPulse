import type { Router } from '@angular/router';

/**
 * After a successful delete the citizen lands on the Active reports tab
 * with the existing deleted notice. A failed delete never navigates.
 */
export const POST_DELETE_DESTINATION = {
  path: '/reports',
  query: { tab: 'active', notice: 'deleted' },
} as const;

/** Navigate after a successful delete only. */
export function navigateAfterSuccessfulDelete(router: Router): Promise<boolean> {
  return router.navigate([POST_DELETE_DESTINATION.path], {
    queryParams: { ...POST_DELETE_DESTINATION.query },
  });
}
