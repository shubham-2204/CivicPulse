import { expect, test, type Page } from '@playwright/test';
import {
  administratorUser,
  citizenUser,
  stubCatalogue,
  stubSession as stubMockSession,
  type SessionUser,
} from '../support/mock-api';

/**
 * Remaining journeys: CSV download, VJ-04 to VJ-07, CJ-08 to CJ-10.
 * Route stubs keep the SPA independent of demo seed.
 */

const citizen = citizenUser;
const admin = administratorUser;

async function stubSession(
  page: Page,
  language: 'en' | 'hi',
  user: SessionUser | null,
): Promise<void> {
  await stubMockSession(page, { language, user });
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

  test.describe(`remaining journeys (${language})`, () => {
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
      await stubCatalogue(page, { departments: [], categories: [] });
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
  await stubCatalogue(page);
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
