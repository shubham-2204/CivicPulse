import { expect, test, type Page } from '@playwright/test';

/**
 * Phase 7 officer screens and journeys (IMP-145 to IMP-150).
 * Route stubs keep the SPA independent of demo seed.
 */

function sessionBody(language: 'en' | 'hi'): object {
  return {
    authenticated: true,
    sessionExpired: false,
    user: { displayName: 'Desk Officer', role: 'OFFICER', landingPath: '/officer/dashboard' },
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

const workItem = {
  id: 31,
  reference: 'CP-OFF-E2E',
  title: 'Assigned drain cover',
  address: 'Test address',
  status: 'ASSIGNED',
  overdue: true,
  dueAt: '2026-01-02T00:00:00Z',
  createdAt: '2026-01-01T00:00:00Z',
  updatedAt: '2026-01-01T00:00:00Z',
  category: { id: 1, code: 'ROADS', name: 'Roads' },
  department: { id: 1, code: 'ROADS', name: 'Roads' },
  zoneCode: 'ZONE_A',
  anonymous: false,
  assignedOfficerName: 'Desk Officer',
};

const dashboardBody = {
  tiles: {
    newAssignments: 3,
    inProgress: 4,
    awaitingCitizenCheck: 2,
    overdue: 1,
    verifiedClosed: 5,
    averageHoursToClosure: 10.5,
  },
  needsAttention: [workItem],
  latest: [{ ...workItem, id: 32, title: 'Newest assignment', overdue: false }],
};

function officerDetail(
  status: string,
  actions: string[],
  extras: Record<string, unknown> = {},
): object {
  return {
    id: 31,
    reference: 'CP-OFF-E2E',
    title: 'Assigned drain cover',
    address: 'Test address',
    status,
    overdue: false,
    dueAt: '2026-01-02T00:00:00Z',
    createdAt: '2026-01-01T00:00:00Z',
    updatedAt: '2026-01-01T00:00:00Z',
    category: { id: 1, code: 'ROADS', name: 'Roads' },
    department: { id: 1, code: 'ROADS', name: 'Roads' },
    zoneCode: 'ZONE_A',
    anonymous: false,
    assignedOfficerName: 'Desk Officer',
    description: 'Drain cover is missing near the crossing.',
    latitude: 26.9124,
    longitude: 75.7873,
    reportedBy: 'REGISTERED',
    resolvedAt: status === 'RESOLVED' || status === 'CLOSED' ? '2026-01-02T00:00:00Z' : null,
    closedAt: status === 'CLOSED' ? '2026-01-03T00:00:00Z' : null,
    evidence: [
      {
        id: 1,
        purpose: 'ORIGINAL',
        contentType: 'image/jpeg',
        width: 64,
        height: 64,
        createdAt: '2026-01-01T00:00:00Z',
        url: '/api/v1/complaints/31/evidence/1',
      },
    ],
    timeline: [
      {
        id: 1,
        eventCode: 'ASSIGNED',
        toStatus: 'ASSIGNED',
        note: 'Assigned to Desk Officer.',
        noteKind: 'SYSTEM',
        subjectName: 'Desk Officer',
        actorName: 'Admin',
        actorIsAnonymous: false,
        createdAt: '2026-01-01T00:00:00Z',
      },
    ],
    actions,
    ...extras,
  };
}

async function stubOfficer(page: Page, language: 'en' | 'hi' = 'en'): Promise<void> {
  await page.route('**/api/v1/session', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify(sessionBody(language)),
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

const jpeg = Buffer.from(
  '/9j/4AAQSkZJRgABAQAAAQABAAD/2wBDAAgGBgcGBQgHBwcJCQgKDBQNDAsLDBkSEw8UHRofHh0aHBwgJC4nICIsIxwcKDcpLDAxNDQ0Hyc5PTgyPC4zNDL/2wBDAQkJCQwLDBgNDRwcHhEjHRofHxJfHx4fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx8fHx//wAALCAABAAEBAREA/8QAHwAAAIgAAgcBAAAAAAAAAAAAAAAHAQYIBQkKCwsA/9k=',
  'base64',
);

const officerCopy = {
  en: {
    officerDashboard: 'Officer dashboard',
    needsAttention: 'Needs attention first',
    newAssignments: 'New assignments',
    myWork: 'My work',
    next: 'Next',
    startWork: 'Start work',
    updated: 'The report has been updated.',
    postUpdate: 'Post update',
    sendForVerification: 'Send for verification',
    beforeAfter: 'Before and after',
    nearbyFeed: 'Nearby feed',
    communityMap: 'Community map',
    insights: 'Insights',
    account: 'Account',
    signOut: 'Sign out',
  },
  hi: {
    officerDashboard: 'अधिकारी डैशबोर्ड',
    needsAttention: 'पहले ध्यान देने योग्य',
    newAssignments: 'नए सौंपे गए कार्य',
    myWork: 'मेरा कार्य',
    next: 'अगला',
    startWork: 'कार्य शुरू करें',
    updated: 'शिकायत अपडेट कर दी गई है।',
    postUpdate: 'अपडेट भेजें',
    sendForVerification: 'सत्यापन के लिए भेजें',
    beforeAfter: 'पहले और बाद की तुलना',
    nearbyFeed: 'आसपास की समस्याएँ',
    communityMap: 'सामुदायिक मानचित्र',
    insights: 'विश्लेषण',
    account: 'खाता',
    signOut: 'साइन आउट',
  },
};

test.describe('Officer journeys OJ-01 to OJ-07', () => {
  for (const language of ['en', 'hi'] as const) {
    const copy = officerCopy[language];

    test(`OJ-01 dashboard figures equal API-40 (${language})`, async ({ page }) => {
      await stubOfficer(page, language);
      await page.route('**/api/v1/officer/dashboard', async (route) => {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify(dashboardBody),
        });
      });
      await page.goto('/officer/dashboard');
      await expect(page.getByRole('heading', { level: 1 })).toHaveText(copy.officerDashboard);
      await expect(page.getByText('3', { exact: true }).first()).toBeVisible();
      await expect(page.getByText('10.5')).toBeVisible();
      await expect(page.getByText(copy.needsAttention)).toBeVisible();
      await expect(page.getByRole('link', { name: copy.newAssignments })).toHaveAttribute(
        'href',
        /status=ASSIGNED/,
      );
      await page.getByRole('link', { name: copy.newAssignments }).click();
      await expect(page).toHaveURL(/\/officer\/work\?status=ASSIGNED/);
    });

    test(`OJ-02 my work filters and paging (${language})`, async ({ page }) => {
      await stubOfficer(page, language);
      await page.route('**/api/v1/officer/complaints**', async (route) => {
        const url = new URL(route.request().url());
        const status = url.searchParams.get('status');
        const pageNo = url.searchParams.get('page');
        const items =
          pageNo === '1'
            ? [{ ...workItem, id: 40, title: 'Second page item', overdue: false }]
            : status === 'IN_PROGRESS'
              ? [{ ...workItem, status: 'IN_PROGRESS', overdue: false, title: 'In progress item' }]
              : [workItem];
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({
            items,
            page: pageNo === '1' ? 1 : 0,
            pageSize: 10,
            totalItems: 11,
            totalPages: 2,
          }),
        });
      });
      await page.goto('/officer/work');
      await expect(page.getByRole('heading', { level: 1 })).toHaveText(copy.myWork);
      await expect(page.getByText('Assigned drain cover').first()).toBeVisible();
      await page.locator('#cp-filter-status').selectOption('IN_PROGRESS');
      await expect(page).toHaveURL(/status=IN_PROGRESS/);
      await expect(page.getByText('In progress item').first()).toBeVisible();
      await page.goto('/officer/work');
      await page.getByRole('button', { name: copy.next }).click();
      await expect(page.getByText('Second page item').first()).toBeVisible();
    });

    test(`OJ-03 start work (${language})`, async ({ page }) => {
      await stubOfficer(page, language);
      let started = false;
      await page.route('**/api/v1/complaints/31', async (route) => {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify(
            started
              ? officerDetail('IN_PROGRESS', ['progress', 'resolve'])
              : officerDetail('ASSIGNED', ['start']),
          ),
        });
      });
      await page.route('**/api/v1/complaints/31/start', async (route) => {
        started = true;
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({
            id: 31,
            status: 'IN_PROGRESS',
            updatedAt: '2026-01-02T00:00:00Z',
          }),
        });
      });
      await page.goto('/complaints/31');
      await page.locator('#officer-start-plan').fill('Replace the missing drain cover');
      await page.getByRole('button', { name: copy.startWork }).click();
      await expect(page.getByText(copy.updated)).toBeVisible();
      await expect(page.getByRole('button', { name: copy.postUpdate })).toBeVisible();
    });

    test(`OJ-04 post a progress update (${language})`, async ({ page }) => {
      await stubOfficer(page, language);
      await page.route('**/api/v1/complaints/31', async (route) => {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify(officerDetail('IN_PROGRESS', ['progress', 'resolve'])),
        });
      });
      await page.route('**/api/v1/complaints/31/progress', async (route) => {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({
            id: 31,
            status: 'IN_PROGRESS',
            updatedAt: '2026-01-01T00:00:00Z',
          }),
        });
      });
      await page.goto('/complaints/31');
      await page.locator('#officer-progress-note').fill('Crew is on site this morning');
      await page.getByRole('button', { name: copy.postUpdate }).click();
      await expect(page.getByText(copy.updated)).toBeVisible();
    });

    test(`OJ-05 resolve with repair evidence (${language})`, async ({ page }) => {
      await stubOfficer(page, language);
      let resolved = false;
      await page.route('**/api/v1/complaints/31', async (route) => {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify(
            resolved
              ? officerDetail('RESOLVED', [], {
                  evidence: [
                    {
                      id: 1,
                      purpose: 'ORIGINAL',
                      contentType: 'image/jpeg',
                      width: 64,
                      height: 64,
                      createdAt: '2026-01-01T00:00:00Z',
                      url: '/api/v1/complaints/31/evidence/1',
                    },
                    {
                      id: 2,
                      purpose: 'REPAIR',
                      contentType: 'image/jpeg',
                      width: 64,
                      height: 64,
                      createdAt: '2026-01-02T00:00:00Z',
                      url: '/api/v1/complaints/31/evidence/2',
                    },
                  ],
                })
              : officerDetail('IN_PROGRESS', ['progress', 'resolve']),
          ),
        });
      });
      await page.route('**/api/v1/complaints/31/resolve', async (route) => {
        resolved = true;
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({ id: 31, status: 'RESOLVED', updatedAt: '2026-01-02T00:00:00Z' }),
        });
      });
      await page.goto('/complaints/31');
      await page.locator('#officer-resolve-note').fill('Replaced the drain cover and sealed it');
      await page.locator('cp-officer-action-panels input[type=file]').setInputFiles({
        name: 'repair.jpg',
        mimeType: 'image/jpeg',
        buffer: jpeg,
      });
      await page.getByRole('button', { name: copy.sendForVerification }).click();
      await expect(page.getByText(copy.updated)).toBeVisible();
      await expect(page.getByRole('heading', { name: copy.beforeAfter })).toBeVisible();
      await expect(page.getByRole('button', { name: copy.postUpdate })).toHaveCount(0);
    });

    test(`OJ-03 stale status goes to SCR-17 (${language})`, async ({ page }) => {
      await stubOfficer(page, language);
      await page.route('**/api/v1/complaints/31', async (route) => {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify(officerDetail('ASSIGNED', ['start'])),
        });
      });
      await page.route('**/api/v1/complaints/31/start', async (route) => {
        await route.fulfill({
          status: 409,
          contentType: 'application/problem+json',
          body: JSON.stringify({
            status: 409,
            code: 'STATUS_CONFLICT',
            title: 'Conflict',
          }),
        });
      });
      await page.goto('/complaints/31');
      await page.locator('#officer-start-plan').fill('Replace the missing drain cover');
      await page.getByRole('button', { name: copy.startWork }).click();
      await expect(page).toHaveURL(/\/error\/status-conflict/);
    });

    test(`OJ-06 closed and reopen then resolve again (${language})`, async ({ page }) => {
      await stubOfficer(page, language);
      let cycle: 'closed' | 'reopened' | 'resolved' = 'closed';
      await page.route('**/api/v1/complaints/31', async (route) => {
        const repair = [
          {
            id: 1,
            purpose: 'ORIGINAL',
            contentType: 'image/jpeg',
            width: 64,
            height: 64,
            createdAt: '2026-01-01T00:00:00Z',
            url: '/api/v1/complaints/31/evidence/1',
          },
          {
            id: 2,
            purpose: 'REPAIR',
            contentType: 'image/jpeg',
            width: 64,
            height: 64,
            createdAt: '2026-01-02T00:00:00Z',
            url: '/api/v1/complaints/31/evidence/2',
          },
        ];
        const latest = [
          ...repair,
          {
            id: 3,
            purpose: 'REPAIR',
            contentType: 'image/jpeg',
            width: 64,
            height: 64,
            createdAt: '2026-01-04T00:00:00Z',
            url: '/api/v1/complaints/31/evidence/3',
          },
        ];
        const body =
          cycle === 'closed'
            ? officerDetail('CLOSED', [], {
                evidence: repair,
                timeline: [
                  {
                    id: 1,
                    eventCode: 'CITIZEN_CONFIRMED',
                    toStatus: 'CLOSED',
                    note: 'Citizen confirmed the repair.',
                    noteKind: 'USER',
                    subjectName: null,
                    actorName: 'Citizen',
                    actorIsAnonymous: false,
                    createdAt: '2026-01-03T00:00:00Z',
                  },
                ],
              })
            : cycle === 'reopened'
              ? officerDetail('IN_PROGRESS', ['progress', 'resolve'], {
                  evidence: repair,
                  timeline: [
                    {
                      id: 1,
                      eventCode: 'REOPENED',
                      toStatus: 'IN_PROGRESS',
                      note: 'The cover is still loose.',
                      noteKind: 'USER',
                      subjectName: null,
                      actorName: 'Citizen',
                      actorIsAnonymous: false,
                      createdAt: '2026-01-03T12:00:00Z',
                    },
                  ],
                })
              : officerDetail('RESOLVED', [], { evidence: latest });
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify(body),
        });
      });
      await page.route('**/api/v1/complaints/31/resolve', async (route) => {
        cycle = 'resolved';
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({ id: 31, status: 'RESOLVED', updatedAt: '2026-01-04T00:00:00Z' }),
        });
      });

      await page.goto('/complaints/31');
      await expect(page.getByText('Citizen confirmed the repair.')).toBeVisible();
      await expect(page.getByRole('button', { name: copy.startWork })).toHaveCount(0);
      await expect(page.locator('.cp-ba__img').first()).toHaveAttribute(
        'src',
        '/api/v1/complaints/31/evidence/2',
      );

      cycle = 'reopened';
      await page.reload();
      await expect(page.getByText('The cover is still loose.')).toBeVisible();
      await expect(page.getByRole('button', { name: copy.postUpdate })).toBeVisible();
      await page.locator('#officer-resolve-note').fill('Reset the cover and tightened bolts');
      await page.locator('cp-officer-action-panels input[type=file]').setInputFiles({
        name: 'repair-2.jpg',
        mimeType: 'image/jpeg',
        buffer: jpeg,
      });
      await page.getByRole('button', { name: copy.sendForVerification }).click();
      await expect(page.getByText(copy.updated)).toBeVisible();
      await expect(page.locator('.cp-ba__img').first()).toHaveAttribute(
        'src',
        '/api/v1/complaints/31/evidence/3',
      );
    });

    test(`OJ-07 shared tools account community insights and sign-out (${language})`, async ({
      page,
    }) => {
      await stubOfficer(page, language);
      let signedIn = true;
      await page.unroute('**/api/v1/session');
      await page.route('**/api/v1/session', async (route) => {
        const body = signedIn
          ? sessionBody(language)
          : {
              ...(sessionBody(language) as Record<string, unknown>),
              authenticated: false,
              user: null,
            };
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify(body),
        });
      });
      await page.route('**/api/v1/profile', async (route) => {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({
            displayName: 'Desk Officer',
            email: 'desk.officer@example.com',
            role: 'OFFICER',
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
      await page.route('**/api/v1/auth/logout', async (route) => {
        signedIn = false;
        await route.fulfill({ status: 204 });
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
      await page.route('**/api/v1/community/feed**', async (route) => {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({
            area: { latitude: null, longitude: null, radiusKm: 5, source: 'CITY' },
            items: [],
          }),
        });
      });
      await page.route('**/api/v1/community/map**', async (route) => {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({
            area: { latitude: null, longitude: null, radiusKm: 5, source: 'CITY' },
            items: [],
          }),
        });
      });
      await page.goto('/community');
      await expect(page.getByRole('heading', { level: 1 })).toHaveText(copy.nearbyFeed);
      await page.goto('/community/map');
      await expect(page.getByRole('heading', { level: 1 })).toHaveText(copy.communityMap);
      await page.route('**/api/v1/insights', async (route) => {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({
            scope: 'ASSIGNED',
            statusCounts: {
              REPORTED: 0,
              ASSIGNED: 1,
              IN_PROGRESS: 0,
              RESOLVED: 0,
              CLOSED: 0,
              REJECTED: 0,
            },
            overdueCount: 0,
            zonesWithComplaints: 1,
            averageHoursToClosure: null,
            byCategory: [],
            byZone: [],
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
      await page.goto('/insights');
      await expect(page.getByRole('heading', { level: 1 })).toHaveText(copy.insights);
      await page.goto('/account');
      await expect(page.getByRole('heading', { level: 1 })).toHaveText(copy.account);
      await page.getByRole('button', { name: copy.signOut }).click();
      await expect(page).toHaveURL(/\/sign-in/);
    });
  }
});
