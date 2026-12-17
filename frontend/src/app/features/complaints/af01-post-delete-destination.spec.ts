import { Af01PostDeleteDestination } from './af01-post-delete-destination';

describe('AF-01 post-delete destination (IMP-128)', () => {
  it('keeps the destination as an explicit proposal awaiting owner approval', () => {
    expect(Af01PostDeleteDestination.isProposalAwaitingOwnerApproval).toBe(true);
    expect(Af01PostDeleteDestination.proposalPath).toBe('/reports');
    expect(Af01PostDeleteDestination.proposalQuery.tab).toBe('active');
  });
});
