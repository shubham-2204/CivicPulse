import { expect, test, type Page } from '@playwright/test';

/**
 * Phase 6 administrator screens (IMP-135 / IMP-136).
 * Route stubs keep the SPA independent of demo seed.
 */

function sessionBody(role: 'ADMINISTRATOR', language: 'en' | 'hi'): object {
  return {
    authenticated: true,
    sessionExpired: false,
    user: { displayName: 'Admin', role, landingPath: '/admin/dashboard' },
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
      pageMax: 10000,
      csvMaxRows: 1000,
      communityWindow: 1000,
      communityIssuesMax: 200,
      openWorkMax: 5000,
      photoMaxBytes: 5242880,
      photoMaxSidePixels: 5000,
      photoMaxTotalPixels: 12000000,
      radiusKmMin: 1,
      radiusKmMax: 50,
      radiusKmDefault: 5,
      duplicateSuggestionRadiusMeters: 250,
      duplicateLinkRadiusMeters: 150,
      sessionMinutes: 30,
      passwordMinLength: 10,
      passwordMaxLength: 72,
      passwordMaxUtf8Bytes: 72,
      zoneRadiusMeters: 4500,
      reverseFallbackRadiusMeters: 2000,
      earthRadiusMeters: 6371000,
    },
    demo: null,
  };
}

const catalogue = {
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
};

const queueItem = {
  id: 21,
  reference: 'CP-ADM-E2E',
  title: 'Admin queue item',
  address: 'Test address',
  status: 'REPORTED',
  overdue: false,
  dueAt: '2026-01-02T00:00:00Z',
  createdAt: '2026-01-01T00:00:00Z',
  updatedAt: '2026-01-01T00:00:00Z',
  category: { id: 1, code: 'ROADS', name: 'Roads' },
  department: { id: 1, code: 'ROADS', name: 'Roads' },
  zoneCode: 'ZONE_A',
  anonymous: false,
  assignedOfficerName: null,
};

async function stubAdmin(page: Page, language: 'en' | 'hi' = 'en'): Promise<void> {
  await page.route('**/api/v1/session', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify(sessionBody('ADMINISTRATOR', language)),
    });
  });
  await page.route('**/api/v1/catalogue', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify(catalogue),
    });
  });
}

test.describe('administrator journeys (IMP-135, IMP-136)', () => {
  test('SCR-12 filters and paging (en)', async ({ page }) => {
    await stubAdmin(page, 'en');
    await page.route('**/api/v1/admin/complaints**', async (route) => {
      const url = new URL(route.request().url());
      const pageNo = url.searchParams.get('page') ?? '0';
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          items:
            pageNo === '1' ? [{ ...queueItem, id: 22, title: 'Second page item' }] : [queueItem],
          page: Number(pageNo),
          pageSize: 10,
          totalItems: 11,
          totalPages: 2,
        }),
      });
    });

    await page.goto('/admin/reports');
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('All reports');
    await expect(
      page.locator('.cp-admin-reports__table').getByRole('link', { name: 'Admin queue item' }),
    ).toBeVisible();

    await page.locator('#cp-filter-status').selectOption('REPORTED');
    await expect(page).toHaveURL(/status=REPORTED/);
    await page.locator('#cp-filter-category').selectOption('1');
    await expect(page).toHaveURL(/categoryId=1/);

    await page.getByRole('button', { name: 'Next' }).click();
    await expect(
      page.locator('.cp-admin-reports__table').getByRole('link', { name: 'Second page item' }),
    ).toBeVisible();
  });

  test('SCR-12 filters and paging (hi)', async ({ page }) => {
    await stubAdmin(page, 'hi');
    await page.route('**/api/v1/admin/complaints**', async (route) => {
      const url = new URL(route.request().url());
      const pageNo = url.searchParams.get('page') ?? '0';
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          items:
            pageNo === '1' ? [{ ...queueItem, id: 22, title: 'Second page item' }] : [queueItem],
          page: Number(pageNo),
          pageSize: 10,
          totalItems: 11,
          totalPages: 2,
        }),
      });
    });
    await page.goto('/admin/reports');
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('[hi] All reports');
    await expect(
      page.locator('.cp-admin-reports__table').getByRole('link', { name: 'Admin queue item' }),
    ).toBeVisible();
    await page.locator('#cp-filter-status').selectOption('REPORTED');
    await expect(page).toHaveURL(/status=REPORTED/);
    await page.locator('#cp-filter-category').selectOption('1');
    await expect(page).toHaveURL(/categoryId=1/);
    await page.getByRole('button', { name: '[hi] Next' }).click();
    await expect(
      page.locator('.cp-admin-reports__table').getByRole('link', { name: 'Second page item' }),
    ).toBeVisible();
  });

  test('SCR-13 create, disable with and without active work, enable', async ({ page }) => {
    await stubAdmin(page, 'en');
    let officers = [
      {
        id: 5,
        displayName: 'Desk Officer',
        email: 'desk@example.com',
        department: { id: 1, name: 'Roads' },
        enabled: true,
        createdAt: '2026-01-01T00:00:00Z',
      },
      {
        id: 7,
        displayName: 'Idle Officer',
        email: 'idle@example.com',
        department: { id: 1, name: 'Roads' },
        enabled: true,
        createdAt: '2026-01-01T00:00:00Z',
      },
    ];

    await page.route('**/api/v1/admin/officers**', async (route) => {
      const url = route.request().url();
      const method = route.request().method();
      if (method === 'GET') {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({ items: officers }),
        });
        return;
      }
      if (method === 'POST' && url.endsWith('/admin/officers')) {
        const created = {
          id: 6,
          displayName: 'New Officer',
          email: 'new.officer@example.com',
          department: { id: 1, name: 'Roads' },
          enabled: true,
          createdAt: '2026-01-02T00:00:00Z',
        };
        officers = [...officers, created];
        await route.fulfill({
          status: 201,
          contentType: 'application/json',
          body: JSON.stringify(created),
        });
        return;
      }
      if (url.includes('/disable')) {
        if (url.includes('/officers/5/')) {
          await route.fulfill({
            status: 409,
            contentType: 'application/problem+json',
            body: JSON.stringify({
              status: 409,
              code: 'OFFICER_HAS_ACTIVE_WORK',
              title: 'Conflict',
            }),
          });
          return;
        }
        officers = officers.map((item) => (item.id === 7 ? { ...item, enabled: false } : item));
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify(officers.find((item) => item.id === 7)),
        });
        return;
      }
      if (url.includes('/enable')) {
        officers = officers.map((item) => (item.id === 7 ? { ...item, enabled: true } : item));
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify(officers.find((item) => item.id === 7)),
        });
        return;
      }
      await route.fallback();
    });

    await page.goto('/admin/officers');
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Officers');
    await expect(page.getByText('Desk Officer')).toBeVisible();
    await expect(page.getByText('Idle Officer')).toBeVisible();

    await page.locator('#officer-display-name').fill('New Officer');
    await page.locator('#officer-email').fill('new.officer@example.com');
    await page.locator('#officer-password').fill('password12');
    await page.locator('#officer-department').selectOption('1');
    await page.getByRole('button', { name: 'Create officer' }).click();
    await expect(page.getByText('Officer created')).toBeVisible();
    await expect(page.getByText('New Officer')).toBeVisible();

    await page.getByRole('button', { name: 'Disable Idle Officer' }).click();
    await page
      .getByRole('alertdialog')
      .getByRole('button', { name: 'Disable', exact: true })
      .click();
    await expect(page.getByText('Officer updated')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Enable Idle Officer' })).toBeVisible();

    await page.getByRole('button', { name: 'Enable Idle Officer' }).click();
    await page.getByRole('dialog').getByRole('button', { name: 'Enable', exact: true }).click();
    await expect(page.getByRole('button', { name: 'Disable Idle Officer' })).toBeVisible();

    await page.getByRole('button', { name: 'Disable Desk Officer' }).click();
    await page
      .getByRole('alertdialog')
      .getByRole('button', { name: 'Disable', exact: true })
      .click();
    await expect(
      page.getByText(
        'This officer has active reports. Complete or reassign their work before disabling the account.',
      ),
    ).toBeVisible();
  });
});
