import { expect, test, type Locator, type Page } from '@playwright/test';
import { attachCspViolationListener } from '../support/csp-guard';
import { citizenUser, officerUser, stubEmptyCommunityFeed, stubSession } from '../support/mock-api';

/**
 * Community map, nearby feed, and issue summary.
 * Route stubs keep the SPA independent of demo seed.
 */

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
  await stubSession(page, {
    user: role === 'CITIZEN' ? citizenUser : { ...officerUser, displayName: 'Officer' },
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
          lat: Number(url.searchParams.get('lat') ?? 26.9124),
          lon: Number(url.searchParams.get('lon') ?? 75.7873),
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
        area: { lat: 26.9124, lon: 75.7873, radiusKm: 5, source: 'HOME' },
        items: [card, ownCard],
      }),
    });
  });
}

test.describe('community journeys', () => {
  test('area change updates the nearby feed request', async ({ page }) => {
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

  test('card link opens the issue summary and support can be pressed once', async ({ page }) => {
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

const MIN_TOUCH_TARGET_PX = 44;
const MAX_ALIGNMENT_OFFSET_PX = 1;

interface ActionLayout {
  textTop: number;
  height: number;
  color: string;
}

function measureAction(action: Locator): Promise<ActionLayout> {
  return action.evaluate((element) => {
    const range = document.createRange();
    range.selectNodeContents(element);
    return {
      textTop: range.getBoundingClientRect().top,
      height: element.getBoundingClientRect().height,
      color: getComputedStyle(element).color,
    };
  });
}

for (const viewport of [
  { name: 'desktop', width: 1366, height: 900 },
  { name: 'tablet', width: 820, height: 1180 },
  { name: 'mobile', width: 390, height: 844 },
]) {
  test.describe(`empty nearby feed actions (${viewport.name})`, () => {
    test.use({ viewport: { width: viewport.width, height: viewport.height } });

    test('widen and report actions are aligned, touch-sized and share one colour', async ({
      page,
    }) => {
      await stubCommunity(page);
      await stubEmptyCommunityFeed(page, 1);

      await page.goto('/community?radiusKm=1');
      const main = page.getByRole('main');
      const widen = main.getByRole('button', { name: 'Widen the area' });
      const report = main.getByRole('link', { name: 'Report an issue' });
      await expect(widen).toBeVisible();
      await expect(report).toBeVisible();

      const widenLayout = await measureAction(widen);
      const reportLayout = await measureAction(report);
      expect(Math.abs(widenLayout.textTop - reportLayout.textTop)).toBeLessThanOrEqual(
        MAX_ALIGNMENT_OFFSET_PX,
      );
      expect(widenLayout.height).toBeGreaterThanOrEqual(MIN_TOUCH_TARGET_PX);
      expect(reportLayout.height).toBeGreaterThanOrEqual(MIN_TOUCH_TARGET_PX);
      await expect(report).toHaveCSS('color', widenLayout.color);
    });
  });
}
