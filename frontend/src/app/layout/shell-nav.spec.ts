import { isNavEntryCurrent, isNavItemCurrent, navItemsFor } from './shell-nav';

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

  it('never marks the visitor sign-in-required report item current', () => {
    const report = navItemsFor(null).find((i) => i.id === 'report')!;
    expect(isNavEntryCurrent(report, '/sign-in')).toBe(false);
    expect(isNavEntryCurrent(report, '/sign-in?next=%2Freport')).toBe(false);
    expect(isNavEntryCurrent(report, '/sign-in?expired=1')).toBe(false);
  });

  it('keeps ordinary items and the citizen report item current on their own routes', () => {
    const track = navItemsFor(null).find((i) => i.id === 'track')!;
    const citizenReport = navItemsFor('CITIZEN').find((i) => i.id === 'report')!;
    expect(isNavEntryCurrent(track, '/track')).toBe(true);
    expect(isNavEntryCurrent(citizenReport, '/report')).toBe(true);
    expect(isNavEntryCurrent(citizenReport, '/report?category=ROADS')).toBe(true);
    expect(isNavEntryCurrent(citizenReport, '/reports')).toBe(false);
  });
});
