import { expect, test, type Page } from '@playwright/test';

/**
 * Phase 5 citizen journey coverage (IMP-129 / CJ-01..CJ-06).
 * Uses route stubs so the SPA screens are exercised without requiring demo seed.
 * Post-delete destination is not asserted while AF-01 is open.
 */

function sessionBody(authenticated: boolean): object {
  const limits = {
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
  };

  return {
    authenticated,
    sessionExpired: false,
    user: authenticated
      ? { displayName: 'Citizen', role: 'CITIZEN', landingPath: '/community' }
      : null,
    preferences: { language: 'en', theme: 'system' },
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
    limits,
    demo: null,
  };
}

async function stubSession(page: Page, authenticated = true): Promise<void> {
  await page.route('**/api/v1/session', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify(sessionBody(authenticated)),
    });
  });
}

test.describe('citizen journeys (IMP-129)', () => {
  test('CJ-01 registration screen is reachable (en)', async ({ page }) => {
    await stubSession(page, false);
    await page.goto('/register');
    await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
    await expect(page.locator('main#main-content')).toBeVisible();
  });

  test('CJ-02 sign-in screen is reachable (en)', async ({ page }) => {
    await stubSession(page, false);
    await page.goto('/sign-in');
    await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
  });

  test('CJ-03 report wizard loads for a citizen (en)', async ({ page }) => {
    await stubSession(page);
    await page.route('**/api/v1/catalogue', async (route) => {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          departments: [{ id: 1, code: 'ROADS', name: 'Roads and Infrastructure', enabled: true }],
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
    await page.goto('/report');
    await expect(page.locator('main#main-content')).toBeVisible();
    await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
  });

  test('CJ-04 My reports active list with filters (en)', async ({ page }) => {
    await stubSession(page);
    await page.route('**/api/v1/me/complaints**', async (route) => {
      if (route.request().url().includes('/deleted')) {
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
        return;
      }
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          page: {
            items: [
              {
                id: 11,
                reference: 'CP-E2E-001',
                title: 'E2E active report',
                address: 'Test address',
                status: 'REPORTED',
                overdue: false,
                dueAt: '2026-01-01T00:00:00Z',
                createdAt: '2026-01-01T00:00:00Z',
                updatedAt: '2026-01-01T00:00:00Z',
                category: { id: 1, code: 'ROADS', name: 'Roads' },
                department: { id: 1, code: 'ROADS', name: 'Roads' },
                zoneCode: 'OTHER',
                anonymous: false,
                assignedOfficerName: null,
              },
            ],
            page: 0,
            pageSize: 10,
            totalItems: 1,
            totalPages: 1,
          },
          counts: {
            REPORTED: 1,
            ASSIGNED: 0,
            IN_PROGRESS: 0,
            RESOLVED: 0,
            CLOSED: 0,
            REJECTED: 0,
          },
        }),
      });
    });
    await page.goto('/reports');
    await expect(page.getByText('E2E active report')).toBeVisible();
    await expect(page.getByText('CP-E2E-001')).toBeVisible();
  });

  test('CJ-05 complaint detail loads facts (en)', async ({ page }) => {
    await stubSession(page);
    await page.route('**/api/v1/complaints/11', async (route) => {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          id: 11,
          reference: 'CP-E2E-001',
          title: 'E2E detail report',
          address: 'Test address',
          status: 'REPORTED',
          overdue: false,
          dueAt: '2026-01-01T00:00:00Z',
          createdAt: '2026-01-01T00:00:00Z',
          updatedAt: '2026-01-01T00:00:00Z',
          category: { id: 1, code: 'ROADS', name: 'Roads' },
          department: { id: 1, code: 'ROADS', name: 'Roads' },
          zoneCode: 'OTHER',
          anonymous: false,
          assignedOfficerName: null,
          description: 'Detail description for e2e coverage.',
          latitude: 26.9124,
          longitude: 75.7873,
          reportedBy: 'YOU',
          resolvedAt: null,
          closedAt: null,
          evidence: [],
          timeline: [
            {
              id: 1,
              eventCode: 'REPORTED',
              toStatus: 'REPORTED',
              note: 'Submitted',
              noteKind: 'SYSTEM',
              subjectName: null,
              actorName: 'Citizen',
              actorIsAnonymous: false,
              createdAt: '2026-01-01T00:00:00Z',
            },
          ],
          actions: ['delete'],
        }),
      });
    });
    await page.goto('/complaints/11');
    await expect(page.getByText('E2E detail report')).toBeVisible();
    await expect(page.getByText('Detail description for e2e coverage.')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Delete report' })).toBeVisible();
  });

  test('CJ-06 delete outcome without asserting AF-01 destination (en)', async ({ page }) => {
    await stubSession(page);
    await page.route('**/api/v1/complaints/11', async (route) => {
      if (route.request().method() === 'GET') {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({
            id: 11,
            reference: 'CP-E2E-001',
            title: 'Delete me',
            address: 'Addr',
            status: 'REPORTED',
            overdue: false,
            dueAt: '2026-01-01T00:00:00Z',
            createdAt: '2026-01-01T00:00:00Z',
            updatedAt: '2026-01-01T00:00:00Z',
            category: { id: 1, code: 'ROADS', name: 'Roads' },
            department: { id: 1, code: 'ROADS', name: 'Roads' },
            zoneCode: 'OTHER',
            anonymous: false,
            assignedOfficerName: null,
            description: 'About to delete this report for e2e.',
            latitude: 26.9,
            longitude: 75.7,
            reportedBy: 'YOU',
            resolvedAt: null,
            closedAt: null,
            evidence: [],
            timeline: [],
            actions: ['delete'],
          }),
        });
        return;
      }
      await route.fallback();
    });
    await page.route('**/api/v1/complaints/11/delete', async (route) => {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          id: 11,
          status: 'REPORTED',
          updatedAt: '2026-01-02T00:00:00Z',
          deleted: true,
        }),
      });
    });
    await page.route('**/api/v1/me/complaints**', async (route) => {
      const url = route.request().url();
      if (url.includes('/deleted')) {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({
            items: [
              {
                id: 11,
                reference: 'CP-E2E-001',
                title: 'Delete me',
                address: 'Addr',
                deletedAt: '2026-01-02T00:00:00Z',
              },
            ],
            page: 0,
            pageSize: 10,
            totalItems: 1,
            totalPages: 1,
          }),
        });
        return;
      }
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          page: {
            items: [],
            page: 0,
            pageSize: 10,
            totalItems: 0,
            totalPages: 0,
          },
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

    await page.goto('/complaints/11');
    await page
      .getByRole('button', { name: /Delete report/i })
      .first()
      .click();
    await page
      .locator('.cp-dialog')
      .getByRole('button', { name: /Delete report/i })
      .click();
    // Assert delete outcome only — do not assert the AF-01 destination screen.
    await expect(page.getByText(/Report deleted/i).first()).toBeVisible({ timeout: 10_000 });
  });

  test('CJ-04 My reports heading in Hindi', async ({ page }) => {
    await stubSession(page);
    await page.route('**/api/v1/me/complaints**', async (route) => {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          page: {
            items: [],
            page: 0,
            pageSize: 10,
            totalItems: 0,
            totalPages: 0,
          },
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
    await page
      .context()
      .addCookies([{ name: 'cp_lang', value: 'hi', url: 'https://127.0.0.1:4203' }]);
    await page.goto('/reports');
    await expect(page.locator('main#main-content')).toBeVisible();
    await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
  });
});
