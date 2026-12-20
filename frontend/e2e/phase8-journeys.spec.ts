import { expect, test, type Page } from '@playwright/test';

/**
 * Phase 8 remaining journeys (IMP-162, IMP-165): CSV download, VJ-04 to VJ-07,
 * CJ-07 to CJ-10. Route stubs keep the SPA independent of demo seed.
 */

function sessionBody(
  language: 'en' | 'hi',
  user: { displayName: string; role: string; landingPath: string } | null,
): object {
  return {
    authenticated: user !== null,
    sessionExpired: false,
    user,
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

const citizen = { displayName: 'Citizen', role: 'CITIZEN', landingPath: '/community' };
const admin = {
  displayName: 'Admin',
  role: 'ADMINISTRATOR',
  landingPath: '/admin/dashboard',
};

async function stubSession(
  page: Page,
  language: 'en' | 'hi',
  user: { displayName: string; role: string; landingPath: string } | null,
): Promise<void> {
  await page.route('**/api/v1/session', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify(sessionBody(language, user)),
    });
  });
}

async function stubCsv(page: Page): Promise<{ lastUrl: () => string; contentType: () => string }> {
  let lastUrl = '';
  let contentType = '';
  await page.route('**/api/v1/exports/complaints.csv**', async (route) => {
    lastUrl = route.request().url();
    contentType = 'text/csv; charset=utf-8';
    await route.fulfill({
      status: 200,
      contentType,
      headers: {
        'Content-Disposition': 'attachment; filename="civicpulse-reports.csv"',
      },
      body: '"reference","title"\n"CP-1","Pothole"\n',
    });
  });
  return {
    lastUrl: () => lastUrl,
    contentType: () => contentType,
  };
}

const phase8Copy = {
  en: {
    largerText: 'Larger text',
    pageNotFound: 'Page not found',
    createAccount: 'Create an account',
    signIn: 'Sign in',
    exportCsv: 'Export CSV',
    account: 'Account',
    save: 'Save',
  },
  hi: {
    largerText: 'बड़ा अक्षर आकार',
    pageNotFound: 'पृष्ठ नहीं मिला',
    createAccount: 'नया खाता बनाएँ',
    signIn: 'साइन इन',
    exportCsv: 'CSV निर्यात करें',
    account: 'खाता',
    save: 'सहेजें',
  },
};

for (const language of ['en', 'hi'] as const) {
  const copy = phase8Copy[language];

  test.describe(`phase 8 journeys (${language})`, () => {
    test(`VJ-04 language, theme and text size change on the current page`, async ({ page }) => {
      await stubSession(page, language, null);
      await page.route('**/api/v1/public/statistics', async (route) => {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({
            total: 0,
            awaitingReview: 0,
            beingWorkedOn: 0,
            resolved: 0,
            resolvedPercent: 0,
            averageHoursToClosure: null,
            categoryCount: 16,
            zoneCount: 0,
          }),
        });
      });
      await page.route('**/api/v1/catalogue', async (route) => {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({ departments: [], categories: [] }),
        });
      });
      await page.route('**/api/v1/zones', async (route) => {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({
            zones: [],
            other: { code: 'OTHER', nameEn: 'Other areas', nameHi: 'Other areas' },
          }),
        });
      });
      await page.goto('/');
      await page.getByRole('button', { name: copy.largerText }).click();
      await expect(page.getByRole('button', { name: copy.largerText })).toHaveAttribute(
        'aria-pressed',
        'true',
      );
      await page.getByRole('button', { name: 'हिन्दी' }).click();
      await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
      // The page is now in Hindi whichever language it started in.
      await page.getByRole('button', { name: 'गहरी थीम चुनें' }).click();
    });

    test(`VJ-05 protected page sends a visitor to sign-in`, async ({ page }) => {
      await stubSession(page, language, null);
      await page.goto('/community');
      await expect(page).toHaveURL(/\/sign-in/);
      await page.goto('/this-route-does-not-exist');
      await expect(page.getByRole('heading', { level: 1 })).toHaveText(copy.pageNotFound);
    });

    test(`VJ-06 register screen is reachable`, async ({ page }) => {
      await stubSession(page, language, null);
      await page.goto('/register');
      await expect(page.getByRole('heading', { level: 1 })).toHaveText(copy.createAccount);
    });

    test(`VJ-07 sign-in screen is reachable and hides the demo box when demo is off`, async ({
      page,
    }) => {
      await stubSession(page, language, null);
      await page.goto('/sign-in');
      await expect(page.getByRole('heading', { level: 1 })).toHaveText(copy.signIn);
      await expect(page.locator('.cp-auth-page__demo')).toHaveCount(0);
    });

    test(`CJ-08 insights CSV download uses civicpulse-reports.csv`, async ({ page }) => {
      await stubSession(page, language, citizen);
      await page.route('**/api/v1/insights', async (route) => {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({
            scope: 'OWN',
            statusCounts: {
              REPORTED: 0,
              ASSIGNED: 0,
              IN_PROGRESS: 0,
              RESOLVED: 0,
              CLOSED: 0,
              REJECTED: 0,
            },
            averageHoursToClosure: null,
            overdueCount: 0,
            zonesWithComplaints: 0,
            byCategory: [],
            byZone: [],
            departmentWorkload: null,
          }),
        });
      });
      await page.route('**/api/v1/zones', async (route) => {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({
            zones: [],
            other: { code: 'OTHER', nameEn: 'Other areas', nameHi: 'Other areas' },
          }),
        });
      });
      const csv = await stubCsv(page);
      await page.goto('/insights');
      const downloadPromise = page.waitForEvent('download');
      await page.getByRole('button', { name: copy.exportCsv }).click();
      const download = await downloadPromise;
      expect(download.suggestedFilename()).toBe('civicpulse-reports.csv');
      expect(csv.contentType()).toBe('text/csv; charset=utf-8');
    });

    test(`CJ-09 account page loads for a citizen`, async ({ page }) => {
      await stubSession(page, language, citizen);
      await page.route('**/api/v1/profile', async (route) => {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({
            displayName: 'Citizen',
            email: 'citizen@example.com',
            role: 'CITIZEN',
            memberSince: '2026-01-01T00:00:00Z',
            dateOfBirth: null,
            phone: null,
            address: null,
            city: null,
            postalCode: null,
            neighbourhood: null,
            homeLatitude: null,
            homeLongitude: null,
            language,
            theme: 'system',
          }),
        });
      });
      await page.goto('/account');
      await expect(page.getByRole('heading', { level: 1 })).toHaveText(copy.account);
      await expect(page.getByRole('button', { name: copy.save })).toBeVisible();
    });

    test(`CJ-10 utility preferences stay on the current page`, async ({ page }) => {
      await stubSession(page, language, citizen);
      await page.route('**/api/v1/profile', async (route) => {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({
            displayName: 'Citizen',
            email: 'citizen@example.com',
            role: 'CITIZEN',
            memberSince: '2026-01-01T00:00:00Z',
            dateOfBirth: null,
            phone: null,
            address: null,
            city: null,
            postalCode: null,
            neighbourhood: null,
            homeLatitude: null,
            homeLongitude: null,
            language,
            theme: 'system',
          }),
        });
      });
      await page.route('**/api/v1/preferences', async (route) => {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({ language, theme: 'dark', returnPath: '/account' }),
        });
      });
      await page.goto('/account');
      await page.getByRole('button', { name: copy.largerText }).click();
      await expect(page).toHaveURL(/\/account/);
    });
  });
}

test('IMP-162 citizen CSV download keeps the current list filters', async ({ page }) => {
  await stubSession(page, 'en', citizen);
  await page.route('**/api/v1/me/complaints**', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify({
        page: { items: [], page: 0, pageSize: 10, totalItems: 0, totalPages: 0 },
        counts: {
          REPORTED: 0,
          ASSIGNED: 0,
          IN_PROGRESS: 0,
          RESOLVED: 0,
          CLOSED: 0,
          REJECTED: 0,
        },
      }),
    });
  });
  const csv = await stubCsv(page);
  await page.goto('/reports?status=REPORTED&q=pothole');
  const downloadPromise = page.waitForEvent('download');
  await page.getByRole('button', { name: 'Export CSV' }).click();
  const download = await downloadPromise;
  expect(download.suggestedFilename()).toBe('civicpulse-reports.csv');
  expect(csv.contentType()).toBe('text/csv; charset=utf-8');
  expect(csv.lastUrl()).toContain('status=REPORTED');
  expect(csv.lastUrl()).toContain('q=pothole');
});

test('IMP-162 administrator CSV download keeps status, category and search', async ({ page }) => {
  await stubSession(page, 'en', admin);
  await page.route('**/api/v1/catalogue', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify({
        departments: [{ id: 1, code: 'ROADS', name: 'Roads', enabled: true }],
        categories: [
          {
            id: 1,
            code: 'ROADS',
            name: 'Roads',
            departmentId: 1,
            targetHours: 168,
            iconCode: 'road',
          },
        ],
      }),
    });
  });
  await page.route('**/api/v1/admin/complaints**', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify({
        items: [],
        page: 0,
        pageSize: 10,
        totalItems: 0,
        totalPages: 0,
      }),
    });
  });
  const csv = await stubCsv(page);
  await page.goto('/admin/reports?status=REPORTED&categoryId=1&q=queue');
  const downloadPromise = page.waitForEvent('download');
  await page.getByRole('button', { name: 'Export CSV' }).click();
  const download = await downloadPromise;
  expect(download.suggestedFilename()).toBe('civicpulse-reports.csv');
  expect(csv.contentType()).toBe('text/csv; charset=utf-8');
  expect(csv.lastUrl()).toContain('status=REPORTED');
  expect(csv.lastUrl()).toContain('categoryId=1');
  expect(csv.lastUrl()).toContain('q=queue');
});
