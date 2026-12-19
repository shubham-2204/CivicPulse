import type { Router } from '@angular/router';
import {
  Af01PostDeleteDestination,
  navigateAfterSuccessfulDelete,
} from './af01-post-delete-destination';

describe('AF-01 post-delete destination (IMP-128, OD-3)', () => {
  it('is the decided SCR-07 Active tab with the deleted notice', () => {
    expect(Af01PostDeleteDestination.path).toBe('/reports');
    expect(Af01PostDeleteDestination.query).toEqual({ tab: 'active', notice: 'deleted' });
    expect('isProposalAwaitingOwnerApproval' in Af01PostDeleteDestination).toBe(false);
  });

  it('navigates to /reports?tab=active&notice=deleted', async () => {
    const navigate = vi.fn().mockResolvedValue(true);
    await navigateAfterSuccessfulDelete({ navigate } as unknown as Router);
    expect(navigate).toHaveBeenCalledWith(['/reports'], {
      queryParams: { tab: 'active', notice: 'deleted' },
    });
  });
});
