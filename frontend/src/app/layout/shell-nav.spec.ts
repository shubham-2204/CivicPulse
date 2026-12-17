import { isNavItemCurrent, navItemsFor } from './shell-nav';

describe('shell navigation (IMP-097)', () => {
  it('returns visitor items including AF-06 hash links and locked report', () => {
    const items = navItemsFor(null);
    expect(items.map((i) => i.id)).toEqual(['home', 'services', 'track', 'how', 'report']);
    expect(items.find((i) => i.id === 'services')?.path).toBe('/#services');
    expect(items.find((i) => i.id === 'report')?.requiresSignIn).toBe(true);
  });

  it('returns citizen landing and no staff-only items', () => {
    const items = navItemsFor('CITIZEN');
    expect(items[0]?.path).toBe('/community');
    expect(items.some((i) => i.action === 'sign-out')).toBe(true);
    expect(items.some((i) => i.path === '/admin/dashboard')).toBe(false);
  });

  it('omits Nearby feed for officer and administrator (AF-11)', () => {
    expect(navItemsFor('OFFICER').some((i) => i.path === '/community')).toBe(false);
    expect(navItemsFor('ADMINISTRATOR').some((i) => i.path === '/community')).toBe(false);
    expect(navItemsFor('OFFICER').some((i) => i.path === '/community/map')).toBe(true);
  });

  it('marks current routes exactly', () => {
    expect(isNavItemCurrent('/community', '/community')).toBe(true);
    expect(isNavItemCurrent('/community', '/community/map')).toBe(false);
    expect(isNavItemCurrent('/community/map', '/community/map')).toBe(true);
    expect(isNavItemCurrent('/#services', '/')).toBe(false);
    expect(isNavItemCurrent('/track', '/track/CP-2026-ABC')).toBe(true);
  });
});
