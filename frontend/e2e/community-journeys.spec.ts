import { expect, test, type Page } from '@playwright/test';
import { attachCspViolationListener } from './csp';

/**
 * Phase 8 community screens (IMP-156 to IMP-158).
 * Route stubs keep the SPA independent of demo seed. PD-01 area query stays provisional.
 */

function sessionBody(role: 'CITIZEN' | 'OFFICER', language: 'en' | 'hi' = 'en'): object {
  return {
    authenticated: true,
    sessionExpired: false,
    user: {
      displayName: role === 'CITIZEN' ? 'Citizen' : 'Officer',
      role,
      landingPath: role === 'CITIZEN' ? '/community' : '/officer/dashboard',
    },
    preferences: { language, theme: 'system' },
    city: { name: 'Jaipur', centre: { lat: 26.9124, lon: 75.7873 }, defaultRadiusKm: 5 },
    maps: {
      street: {
        urlTemplate: 'https://tile.openstreetmap.org/{z}/{x}/{y}.png',
        attribution: '© OpenStreetMap',
        maxZoom: 19,
      },
      satellite: {
        urlTemplate: 'https://tile.openstreetmap.org/{z}/{x}/{y}.png',
        attribution: '© OpenStreetMap',
        maxZoom: 19,
      },
    },
    limits: {
      titleMinLength: 5,
      titleMaxLength: 120,
      descriptionMinLength: 15,
      descriptionMaxLength: 2000,
      addressMinLength: 5,
      addressMaxLength: 250,
      noteMinLength: 5,
      noteMaxLength: 1000,
      pageSize: 10,
      pageMax: 1000,
      csvMaxRows: 1000,
      communityWindow: 200,
      communityIssuesMax: 200,
      openWorkMax: 50,
      photoMaxBytes: 5_242_880,
      photoMaxSidePixels: 5000,
      photoMaxTotalPixels: 12_000_000,
      radiusKmMin: 1,
      radiusKmMax: 50,
      radiusKmDefault: 5,
      duplicateSuggestionRadiusMeters: 250,
      duplicateLinkRadiusMeters: 150,
      sessionMinutes: 30,
      passwordMinLength: 10,
      passwordMaxLength: 72,
      passwordMaxUtf8Bytes: 72,
      zoneRadiusMeters: 5000,
      reverseFallbackRadiusMeters: 500,
      earthRadiusMeters: 6_371_000,
    },
    demo: null,
  };
}

const card = {
  complaintId: 11,
  reference: 'CP-11',
  title: 'Pothole near market',
  category: { id: 1, code: 'ROADS', name: 'Roads' },
  address: 'Market road',
  zoneCode: 'OTHER',
  status: 'REPORTED',
  progressPercent: 0,
  reporterCount: 1,
  supporterCount: 2,
  priority: 'LOW',
  distanceMeters: 120,
  latitude: 26.91,
  longitude: 75.79,
  mine: false,
  supportedByMe: false,
};

const ownCard = { ...card, complaintId: 12, reference: 'CP-12', title: 'Own pothole', mine: true };

async function stubCommunity(page: Page, role: 'CITIZEN' | 'OFFICER' = 'CITIZEN'): Promise<void> {
  await page.route('**/api/v1/session', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify(sessionBody(role)),
    });
  });
  await page.route('**/api/v1/profile', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify({
        displayName: role === 'CITIZEN' ? 'Citizen' : 'Officer',
        email: 'user@example.com',
        role,
        memberSince: '2026-01-01T00:00:00Z',
        dateOfBirth: null,
        phone: null,
        address: null,
        city: null,
        postalCode: null,
        neighbourhood: null,
        homeLatitude: 26.9124,
        homeLongitude: 75.7873,
        language: 'en',
        theme: 'system',
      }),
    });
  });
  await page.route('**/api/v1/zones', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify({
        zones: [
          {
            code: 'Z1',
            nameEn: 'Fixture Zone',
            nameHi: 'Fixture Zone',
            centre: { lat: 26.91, lon: 75.79 },
            localityCount: 1,
          },
        ],
        other: { code: 'OTHER', nameEn: 'Other areas', nameHi: 'Other areas' },
      }),
    });
  });
  await page.route('**/api/v1/community/feed**', async (route) => {
    const url = new URL(route.request().url());
    const radius = url.searchParams.get('radiusKm') ?? '5';
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify({
        area: {
          latitude: Number(url.searchParams.get('lat') ?? 26.9124),
          longitude: Number(url.searchParams.get('lon') ?? 75.7873),
          radiusKm: Number(radius),
          source: url.searchParams.get('lat') ? 'REQUEST' : 'HOME',
        },
        items: [card],
      }),
    });
  });
  await page.route('**/api/v1/community/map**', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify({
        area: { latitude: 26.9124, longitude: 75.7873, radiusKm: 5, source: 'HOME' },
        items: [card, ownCard],
      }),
    });
  });
}

test.describe('community journeys (IMP-156 to IMP-158 / CJ-07)', () => {
  test('CJ-07 area change updates the nearby feed request', async ({ page }) => {
    const violations = attachCspViolationListener(page);
    await stubCommunity(page);
    await page.goto('/community');
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Nearby feed');
    await expect(page.getByText('Pothole near market')).toBeVisible();
    await page.locator('#area-radius-num').fill('8');
    await page.locator('#area-radius-num').dispatchEvent('change');
    await expect(page).toHaveURL(/radiusKm=8/);
    expect(violations()).toEqual([]);
  });

  test('CJ-07 card link opens the issue summary and support can be pressed once', async ({
    page,
  }) => {
    await stubCommunity(page);
    let supports = 0;
    await page.route('**/api/v1/community/issues/11', async (route) => {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          ...card,
          createdAt: '2026-01-01T00:00:00Z',
          publicTimeline: [
            { eventCode: 'REPORTED', status: 'REPORTED', at: '2026-01-01T00:00:00Z' },
          ],
          canOpenFullReport: false,
          canSupport: supports === 0,
          supportedByMe: supports > 0,
          supporterCount: 2 + supports,
        }),
      });
    });
    await page.route('**/api/v1/community/issues/11/support', async (route) => {
      supports += 1;
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({ supported: true, supporterCount: 3 }),
      });
    });
    await page.goto('/community');
    await page.getByRole('link', { name: 'Pothole near market' }).click();
    await expect(page.getByRole('heading', { level: 1 })).toContainText('Pothole near market');
    await page.getByRole('button', { name: 'Support Pothole near market' }).click();
    await expect(page.getByRole('button', { name: 'Supported Pothole near market' })).toBeVisible();
    await page
      .getByRole('button', { name: 'Supported Pothole near market' })
      .click({ force: true });
    expect(supports).toBe(1);
  });

  test('own complaint on the summary has no support control', async ({ page }) => {
    await stubCommunity(page);
    await page.route('**/api/v1/community/issues/12', async (route) => {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          ...ownCard,
          createdAt: '2026-01-01T00:00:00Z',
          publicTimeline: [
            { eventCode: 'REPORTED', status: 'REPORTED', at: '2026-01-01T00:00:00Z' },
          ],
          canOpenFullReport: true,
          canSupport: false,
        }),
      });
    });
    await page.goto('/community/issues/12');
    await expect(page.getByRole('heading', { level: 1 })).toContainText('Own pothole');
    await expect(page.getByRole('button', { name: /Support/ })).toHaveCount(0);
    await expect(page.getByRole('link', { name: 'Back to community' })).toBeVisible();
    await expect(page.getByRole('link', { name: 'Open full report' })).toBeVisible();
  });

  test('selecting a feed card marker highlight uses the card list as the map equivalent', async ({
    page,
  }) => {
    await stubCommunity(page);
    await page.goto('/community/map');
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Community map');
    await expect(page.getByText('Yours')).toBeVisible();
    await expect(page.getByText('High · 5+ citizens')).toBeVisible();
    await page.getByRole('button', { name: /2 markers/ }).click();
    const marker = page.locator('.leaflet-marker-icon[aria-label*="Pothole near market"]');
    await expect(marker.first()).toBeVisible({ timeout: 15_000 });
    await marker.first().click();
    await expect(page.locator('.cp-community-card--selected')).toBeVisible();
    await expect(page.getByText('1 of 2 selected')).toBeVisible();
  });
});
