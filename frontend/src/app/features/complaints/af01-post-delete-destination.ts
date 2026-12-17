import type { Router } from '@angular/router';

/**
 * AF-01 named holder for post-delete navigation (open owner decision).
 *
 * Approved sources do not state where the citizen lands after a successful
 * delete from SCR-06. The plan proposal is SCR-07 Active tab (`/reports` with
 * tab=active). Until the owner decides, this destination is a proposal only
 * and must not be treated as approved behaviour. Tests must not assert this
 * destination while AF-01 remains open.
 */
export const Af01PostDeleteDestination = {
  /** Plan proposal awaiting owner approval — not approved product behaviour. */
  proposalPath: '/reports',
  proposalQuery: { tab: 'active', notice: 'deleted' } as const,
  isProposalAwaitingOwnerApproval: true,
} as const;

/** Navigate after a successful delete. Destination is the AF-01 proposal only. */
export function navigateAfterSuccessfulDelete(router: Router): Promise<boolean> {
  return router.navigate([Af01PostDeleteDestination.proposalPath], {
    queryParams: { ...Af01PostDeleteDestination.proposalQuery },
  });
}
