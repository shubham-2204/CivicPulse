import { expect, test, type Page } from '@playwright/test';

/**
 * Phase 8 public screens (IMP-159 to IMP-161, IMP-165): VJ-01, VJ-02, VJ-03 and Insights per role.
 * Route stubs keep the SPA independent of demo seed.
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

const catalogue = {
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
};

const zones = {
  zones: [],
  other: { code: 'OTHER', nameEn: 'Other areas', nameHi: 'अन्य क्षेत्र' },
};

const stats = {
  total: 4,
  awaitingReview: 1,
  beingWorkedOn: 2,
  resolved: 1,
  resolvedPercent: 25,
  averageHoursToClosure: 10.5,
  categoryCount: 16,
  zoneCount: 1,
};

const tracking = {
  reference: 'CP-2026-ABCDEF123456',
  title: 'Pothole near market',
  category: { name: 'Roads' },
  department: { name: 'Roads' },
  status: 'IN_PROGRESS',
  zoneCode: 'OTHER',
  address: 'Market road',
  createdAt: '2026-01-01T00:00:00Z',
  dueAt: '2026-01-02T00:00:00Z',
  overdue: true,
  updatedAt: '2026-01-03T00:00:00Z',
  timeline: [
    { eventCode: 'REPORTED', status: 'REPORTED', at: '2026-01-01T00:00:00Z' },
    { eventCode: 'WORK_STARTED', status: 'IN_PROGRESS', at: '2026-01-03T00:00:00Z' },
  ],
};

function insightsBody(scope: 'OWN' | 'ASSIGNED' | 'ALL'): object {
  return {
    scope,
    statusCounts: {
      REPORTED: 1,
      ASSIGNED: 1,
      IN_PROGRESS: 1,
      RESOLVED: 0,
      CLOSED: 1,
      REJECTED: 0,
    },
    overdueCount: 1,
    zonesWithComplaints: 1,
    averageHoursToClosure: scope === 'OWN' ? null : 8.5,
    byCategory: [{ category: { id: 1, code: 'ROADS', name: 'Roads' }, count: 4 }],
    byZone: [{ zoneCode: 'OTHER', count: 4 }],
    ...(scope === 'ALL'
      ? {
          departmentWorkload: [
            {
              department: { id: 1, code: 'ROADS', name: 'Roads' },
              open: 3,
              overdue: 1,
              closed: 1,
            },
          ],
        }
      : {}),
  };
}

async function stubPublic(page: Page, language: 'en' | 'hi'): Promise<void> {
  await page.route('**/api/v1/session', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify(sessionBody(language, null)),
    });
  });
  await page.route('**/api/v1/public/statistics', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify(stats),
    });
  });
  await page.route('**/api/v1/catalogue', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify(catalogue),
    });
  });
  await page.route('**/api/v1/zones', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify(zones),
    });
  });
}

async function stubInsights(
  page: Page,
  language: 'en' | 'hi',
  user: { displayName: string; role: string; landingPath: string },
  scope: 'OWN' | 'ASSIGNED' | 'ALL',
): Promise<void> {
  await page.route('**/api/v1/session', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify(sessionBody(language, user)),
    });
  });
  await page.route('**/api/v1/insights', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify(insightsBody(scope)),
    });
  });
  await page.route('**/api/v1/zones', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify(zones),
    });
  });
}

const publicCopy = {
  en: {
    figures: 'City-wide figures',
    services: 'Services',
    howItWorks: 'How it works',
    anonymity: 'Anonymity',
    zones: 'Zones',
    report: 'Report an issue',
    trackTitle: 'Track a complaint',
    whereToFind: 'Where to find a reference',
    trackAction: 'Track',
    overdue: 'Overdue',
    privacy: 'Names, contacts and officer notes are private.',
    notFound: 'No complaint found with this reference number.',
  },
  hi: {
    figures: 'शहर-व्यापी आँकड़े',
    services: 'नागरिक सेवाएँ',
    howItWorks: 'यह कैसे काम करता है',
    anonymity: 'गोपनीय शिकायत सुविधा',
    zones: 'नगर ज़ोन',
    report: 'समस्या दर्ज करें',
    trackTitle: 'शिकायत ट्रैक करें',
    whereToFind: 'संदर्भ संख्या कहाँ मिलेगी',
    trackAction: 'खोजें',
    overdue: 'समयावधि पार',
    privacy: 'नाम, संपर्क जानकारी और अधिकारियों की आंतरिक टिप्पणियाँ गोपनीय रहती हैं।',
    notFound: 'इस संदर्भ संख्या से कोई शिकायत नहीं मिली।',
  },
};

for (const language of ['en', 'hi'] as const) {
  const copy = publicCopy[language];

  test.describe(`public journeys (${language})`, () => {
    test(`VJ-01 home shows figures, catalogue, zones, how it works and anonymity`, async ({
      page,
    }) => {
      await stubPublic(page, language);
      await page.goto('/');
      await expect(page.getByRole('heading', { level: 1 })).toHaveText('CivicPulse');
      await expect(page.getByText(copy.figures)).toBeVisible();
      await expect(page.getByRole('heading', { name: copy.services })).toBeVisible();
      await expect(page.getByRole('heading', { name: copy.howItWorks })).toBeVisible();
      await expect(page.getByRole('heading', { name: copy.anonymity })).toBeVisible();
      await expect(page.getByRole('heading', { name: copy.zones })).toBeVisible();
      await expect(page.locator('#services')).toBeVisible();
      await expect(page.locator('#how-it-works')).toBeVisible();
      await expect(page.getByRole('link', { name: copy.report }).first()).toBeVisible();
    });

    test(`VJ-02 track by reference shows public progress and uniform not-found`, async ({
      page,
    }) => {
      await stubPublic(page, language);
      await page.route('**/api/v1/public/tracking/**', async (route) => {
        const url = route.request().url();
        if (url.includes('CP-2026-ABCDEF123456')) {
          await route.fulfill({
            status: 200,
            contentType: 'application/json',
            body: JSON.stringify(tracking),
          });
          return;
        }
        await route.fulfill({
          status: 404,
          contentType: 'application/problem+json',
          body: JSON.stringify({
            status: 404,
            code: 'TRACKING_NOT_FOUND',
            title: 'No complaint found with this reference number.',
          }),
        });
      });

      await page.goto('/track');
      await expect(page.getByRole('heading', { level: 1 })).toHaveText(copy.trackTitle);
      await expect(page.getByText(copy.whereToFind)).toBeVisible();
      await page.locator('#cp-track-reference').fill('CP-2026-ABCDEF123456');
      await page.locator('.cp-track-page').getByRole('button', { name: copy.trackAction }).click();
      await expect(page).toHaveURL(/\/track\/CP-2026-ABCDEF123456/);
      await expect(page.getByText('Pothole near market')).toBeVisible();
      await expect(page.getByText('Market road')).toBeVisible();
      await expect(page.getByText(copy.overdue)).toBeVisible();
      await expect(page.getByText(copy.privacy)).toBeVisible();
      await expect(page.getByRole('link', { name: /full report/i })).toHaveCount(0);

      await page.goto('/track/UNKNOWN-REF');
      await expect(page.getByText(copy.notFound)).toBeVisible();
    });

    test(`VJ-03 category and report send a visitor to sign-in`, async ({ page }) => {
      await stubPublic(page, language);
      await page.goto('/');
      await page.locator('a.cp-home__category').first().click();
      await expect(page).toHaveURL(/\/sign-in/);
      await page.goto('/');
      await page.getByRole('link', { name: copy.report }).first().click();
      await expect(page).toHaveURL(/\/sign-in/);
    });
  });
}

const roles = [
  {
    role: 'CITIZEN',
    scope: 'OWN' as const,
    label: { en: 'Your own reports', hi: 'आपकी अपनी शिकायतें' },
    user: { displayName: 'Citizen', role: 'CITIZEN', landingPath: '/community' },
  },
  {
    role: 'OFFICER',
    scope: 'ASSIGNED' as const,
    label: { en: 'Your assigned reports', hi: 'आपको सौंपी गई शिकायतें' },
    user: { displayName: 'Officer', role: 'OFFICER', landingPath: '/officer/dashboard' },
  },
  {
    role: 'ADMINISTRATOR',
    scope: 'ALL' as const,
    label: { en: 'All community reports', hi: 'सभी सामुदायिक शिकायतें' },
    user: { displayName: 'Admin', role: 'ADMINISTRATOR', landingPath: '/admin/dashboard' },
  },
];

const insightsCopy = {
  en: {
    title: 'Insights',
    byService: 'Complaints by service',
    byZone: 'Complaints by zone',
    workload: 'Department workload',
  },
  hi: {
    title: 'विश्लेषण',
    byService: 'सेवा श्रेणी के अनुसार शिकायतें',
    byZone: 'ज़ोन के अनुसार शिकायतें',
    workload: 'विभागवार कार्यभार',
  },
};

for (const language of ['en', 'hi'] as const) {
  const copy = insightsCopy[language];
  for (const item of roles) {
    test(`SCR-10 insights for ${item.role} (${language})`, async ({ page }) => {
      await stubInsights(page, language, item.user, item.scope);
      await page.goto('/insights');
      await expect(page.getByRole('heading', { level: 1 })).toHaveText(copy.title);
      await expect(page.getByText(item.label[language])).toBeVisible();
      await expect(page.getByText(copy.byService)).toBeVisible();
      await expect(page.getByText(copy.byZone)).toBeVisible();
      if (item.scope === 'ALL') {
        await expect(page.getByText(copy.workload)).toBeVisible();
      } else {
        await expect(page.getByText(copy.workload)).toHaveCount(0);
      }
      if (item.scope === 'OWN') {
        // OD-7: an absent average shows an em dash, never a hyphen.
        await expect(page.locator('.cp-kpi__value', { hasText: /^—$/ })).toBeVisible();
      }
    });
  }
}
