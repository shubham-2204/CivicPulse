import type { Router } from '@angular/router';
import { POST_DELETE_DESTINATION, navigateAfterSuccessfulDelete } from './post-delete-navigation';

describe('post-delete navigation', () => {
  it('lands on the Active reports tab with the deleted notice', () => {
    expect(POST_DELETE_DESTINATION.path).toBe('/reports');
    expect(POST_DELETE_DESTINATION.query).toEqual({ tab: 'active', notice: 'deleted' });
    expect('isProposalAwaitingOwnerApproval' in POST_DELETE_DESTINATION).toBe(false);
  });

  it('navigates to /reports?tab=active&notice=deleted', async () => {
    const navigate = vi.fn().mockResolvedValue(true);
    await navigateAfterSuccessfulDelete({ navigate } as unknown as Router);
    expect(navigate).toHaveBeenCalledWith(['/reports'], {
      queryParams: { tab: 'active', notice: 'deleted' },
    });
  });
});
