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

const dashboardBody = {
  tiles: {
    all: 12,
    awaitingReview: 3,
    assignedOrInProgress: 4,
    overdue: 2,
    verifiedClosed: 3,
    averageHoursToClosure: 10.5,
    activeOfficers: 6,
  },
  awaitingReview: [queueItem],
  departmentWorkload: [
    { department: { id: 1, code: 'ROADS', name: 'Roads' }, open: 4, overdue: 1, closed: 2 },
  ],
  overdue: [{ ...queueItem, id: 23, title: 'Overdue item', overdue: true }],
  overdueTotal: 2,
  byZone: [{ zoneCode: 'ZONE_A', count: 12 }],
  topServices: [{ category: { id: 1, code: 'ROADS', name: 'Roads' }, count: 12 }],
};

function adminDetail(status: string, actions: string[]): object {
  return {
    id: 21,
    reference: 'CP-ADM-E2E',
    title: 'Admin queue item',
    address: 'Test address',
    status,
    overdue: false,
    dueAt: '2026-01-02T00:00:00Z',
    createdAt: '2026-01-01T00:00:00Z',
    updatedAt: '2026-01-01T00:00:00Z',
    category: { id: 1, code: 'ROADS', name: 'Roads' },
    department: { id: 1, code: 'ROADS', name: 'Roads and Infrastructure' },
    zoneCode: 'ZONE_A',
    anonymous: true,
    assignedOfficerName: status === 'ASSIGNED' ? 'Desk Officer' : null,
    description: 'Administrator detail for assignment.',
    latitude: 26.9124,
    longitude: 75.7873,
    reportedBy: 'ANONYMOUS',
    resolvedAt: null,
    closedAt: null,
    evidence: [],
    timeline: [],
    actions,
  };
}

const adminCopy = {
  en: {
    adminDashboard: 'Administrator dashboard',
    overdueOneOfTwo: '1 of 2',
    allComplaintsTile: 'All complaints, 12',
    anonymousReporter: 'Anonymous citizen',
    assignTeam: 'Assign the right team',
    assignReport: 'Assign report',
    rejectWithReason: 'Reject with reason',
    updated: 'The report has been updated.',
  },
  hi: {
    adminDashboard: 'प्रशासक डैशबोर्ड',
    overdueOneOfTwo: '2 में से 1',
    allComplaintsTile: 'कुल शिकायतें, 12',
    anonymousReporter: 'गुमनाम नागरिक',
    assignTeam: 'उपयुक्त टीम को सौंपें',
    assignReport: 'शिकायत सौंपें',
    rejectWithReason: 'कारण सहित अस्वीकार करें',
    updated: 'शिकायत अपडेट कर दी गई है।',
  },
};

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
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('सभी शिकायतें');
    await expect(
      page.locator('.cp-admin-reports__table').getByRole('link', { name: 'Admin queue item' }),
    ).toBeVisible();
    await page.locator('#cp-filter-status').selectOption('REPORTED');
    await expect(page).toHaveURL(/status=REPORTED/);
    await page.locator('#cp-filter-category').selectOption('1');
    await expect(page).toHaveURL(/categoryId=1/);
    await page.getByRole('button', { name: 'अगला' }).click();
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

test.describe('administrator journeys AJ-01 to AJ-05 (IMP-137 to IMP-140)', () => {
  for (const language of ['en', 'hi'] as const) {
    test(`AJ-01 dashboard figures equal API-39 (${language})`, async ({ page }) => {
      await stubAdmin(page, language);
      await page.route('**/api/v1/admin/dashboard', async (route) => {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify(dashboardBody),
        });
      });
      await page.goto('/admin/dashboard');
      const copy = adminCopy[language];
      await expect(page.getByRole('heading', { level: 1 })).toHaveText(copy.adminDashboard);
      await expect(page.getByText('12', { exact: true }).first()).toBeVisible();
      await expect(page.getByText('10.5')).toBeVisible();
      await expect(page.getByText('Admin queue item')).toBeVisible();
      await expect(page.getByText(copy.overdueOneOfTwo)).toBeVisible();
      await page.getByRole('link', { name: copy.allComplaintsTile }).click();
      await expect(page).toHaveURL(/\/admin\/reports/);
    });

    test(`AJ-02 open a queue row on SCR-06 (${language})`, async ({ page }) => {
      await stubAdmin(page, language);
      await page.route('**/api/v1/admin/complaints**', async (route) => {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({
            items: [queueItem],
            page: 0,
            pageSize: 10,
            totalItems: 1,
            totalPages: 1,
          }),
        });
      });
      await page.route('**/api/v1/complaints/21', async (route) => {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify(adminDetail('REPORTED', ['assign', 'reject'])),
        });
      });
      await page.route('**/api/v1/admin/officers**', async (route) => {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({
            items: [
              {
                id: 5,
                displayName: 'Desk Officer',
                email: 'desk@example.com',
                department: { id: 1, name: 'Roads' },
                enabled: true,
                createdAt: '2026-01-01T00:00:00Z',
              },
            ],
          }),
        });
      });
      await page.goto('/admin/reports');
      await page
        .locator('.cp-admin-reports__table')
        .getByRole('link', { name: 'Admin queue item' })
        .click();
      await expect(page.getByText('Administrator detail for assignment.')).toBeVisible();
      await expect(
        page.getByText(adminCopy[language].anonymousReporter, { exact: true }),
      ).toBeVisible();
    });

    test(`AJ-03 assign a reported complaint (${language})`, async ({ page }) => {
      await stubAdmin(page, language);
      let assigned = false;
      await page.route('**/api/v1/complaints/21', async (route) => {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify(
            assigned
              ? adminDetail('ASSIGNED', ['reassign'])
              : adminDetail('REPORTED', ['assign', 'reject']),
          ),
        });
      });
      await page.route('**/api/v1/admin/officers**', async (route) => {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({
            items: [
              {
                id: 5,
                displayName: 'Desk Officer',
                email: 'desk@example.com',
                department: { id: 1, name: 'Roads' },
                enabled: true,
                createdAt: '2026-01-01T00:00:00Z',
              },
            ],
          }),
        });
      });
      await page.route('**/api/v1/complaints/21/assign', async (route) => {
        assigned = true;
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({ id: 21, status: 'ASSIGNED', updatedAt: '2026-01-02T00:00:00Z' }),
        });
      });
      await page.goto('/complaints/21');
      const copy = adminCopy[language];
      await expect(page.getByRole('heading', { name: copy.assignTeam })).toBeVisible();
      await page.locator('#admin-assign-officer').selectOption('5');
      await page.locator('#admin-assign-reason').fill('Please handle this report');
      await page.getByRole('button', { name: copy.assignReport }).click();
      await expect(page.getByText(copy.updated)).toBeVisible();
    });

    test(`AJ-04 reject a reported complaint (${language})`, async ({ page }) => {
      await stubAdmin(page, language);
      let rejected = false;
      await page.route('**/api/v1/complaints/21', async (route) => {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify(
            rejected ? adminDetail('REJECTED', []) : adminDetail('REPORTED', ['assign', 'reject']),
          ),
        });
      });
      await page.route('**/api/v1/admin/officers**', async (route) => {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({
            items: [
              {
                id: 5,
                displayName: 'Desk Officer',
                email: 'desk@example.com',
                department: { id: 1, name: 'Roads' },
                enabled: true,
                createdAt: '2026-01-01T00:00:00Z',
              },
            ],
          }),
        });
      });
      await page.route('**/api/v1/complaints/21/reject', async (route) => {
        rejected = true;
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({ id: 21, status: 'REJECTED', updatedAt: '2026-01-02T00:00:00Z' }),
        });
      });
      await page.goto('/complaints/21');
      const copy = adminCopy[language];
      await page.locator('#admin-reject-reason').fill('Outside municipal remit area');
      await page.getByRole('button', { name: copy.rejectWithReason }).click();
      await expect(page.getByText(copy.updated)).toBeVisible();
    });

    test(`AJ-04 reject and stale conflict (${language})`, async ({ page }) => {
      await stubAdmin(page, language);
      await page.route('**/api/v1/complaints/21', async (route) => {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify(adminDetail('REPORTED', ['assign', 'reject'])),
        });
      });
      await page.route('**/api/v1/admin/officers**', async (route) => {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({ items: [] }),
        });
      });
      await page.route('**/api/v1/complaints/21/reject', async (route) => {
        await route.fulfill({
          status: 409,
          contentType: 'application/problem+json',
          body: JSON.stringify({
            status: 409,
            code: 'REJECT_STATUS_CONFLICT',
            title: 'Conflict',
          }),
        });
      });
      await page.goto('/complaints/21');
      await page.locator('#admin-reject-reason').fill('Outside municipal remit area');
      await page.getByRole('button', { name: adminCopy[language].rejectWithReason }).click();
      await expect(page).toHaveURL(/\/error\/status-conflict/);
    });
  }

  test('AJ-05 officers screen in Hindi', async ({ page }) => {
    await stubAdmin(page, 'hi');
    await page.route('**/api/v1/admin/officers**', async (route) => {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({ items: [] }),
      });
    });
    await page.goto('/admin/officers');
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('अधिकारीगण');
  });
});
