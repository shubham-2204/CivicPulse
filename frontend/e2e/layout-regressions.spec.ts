import { expect, test, type Page } from '@playwright/test';

/**
 * Regression coverage for E2E defects DEF-01, DEF-03 and DEF-05.
 * Stacking is only observable in a real browser, so these assertions use real pointer
 * clicks and elementFromPoint rather than DOM visibility.
 */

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

const tiles = {
  urlTemplate: 'https://tile.openstreetmap.org/{z}/{x}/{y}.png',
  attribution: '© OpenStreetMap',
  maxZoom: 19,
};

async function stubSession(page: Page, authenticated: boolean): Promise<void> {
  await page.route('**/api/v1/session', (route) =>
    route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify({
        authenticated,
        sessionExpired: false,
        user: authenticated
          ? { displayName: 'Citizen', role: 'CITIZEN', landingPath: '/community' }
          : null,
        preferences: { language: 'en', theme: 'system' },
        city: { name: 'Jaipur', centre: { lat: 26.9124, lon: 75.7873 }, defaultRadiusKm: 5 },
        maps: { street: tiles, satellite: tiles },
        limits,
        demo: null,
      }),
    }),
  );
  await page.route('https://tile.openstreetmap.org/**', (route) => route.abort());
}

/** Returns true when the topmost element at the centre of `selector` lies inside `container`. */
async function topmostIsInside(page: Page, selector: string, container: string): Promise<boolean> {
  return page.evaluate(
    ([sel, box]) => {
      const target = document.querySelector(sel);
      if (!target) return false;
      target.scrollIntoView({ block: 'center', inline: 'center' });
      const rect = target.getBoundingClientRect();
      const hit = document.elementFromPoint(rect.left + rect.width / 2, rect.top + rect.height / 2);
      return !!hit?.closest(box);
    },
    [selector, container] as const,
  );
}

const menuButton = 'button[aria-controls="cp-nav-drawer"]';

/** The shell closes the drawer on NavigationEnd, so open it only after the route has settled. */
async function openSignInDrawer(page: Page): Promise<void> {
  await page.goto('/sign-in');
  await expect(page.getByRole('heading', { level: 1, name: 'Sign in' })).toBeVisible();
  await page.locator(menuButton).click();
  await expect(page.locator('#cp-nav-drawer')).toBeVisible();
}

test.describe('DEF-01 text links render their label', () => {
  test('sign-in, register and not-found links have names and size', async ({ page }) => {
    await stubSession(page, false);

    await page.goto('/sign-in');
    const register = page.locator('main').getByRole('link', { name: 'Register' });
    await expect(register).toBeVisible();
    await expect(register).toHaveAttribute('href', '/register');

    await page.goto('/register');
    const signIn = page.locator('main').getByRole('link', { name: 'Sign in' });
    await expect(signIn).toBeVisible();
    await expect(signIn).toHaveAttribute('href', '/sign-in');

    await page.goto('/no-such-page');
    const home = page.locator('main').getByRole('link', { name: 'Return to the home page' });
    await expect(home).toBeVisible();
    const box = await home.boundingBox();
    expect(box!.width).toBeGreaterThan(0);
    expect(box!.height).toBeGreaterThan(0);
  });
});

for (const viewport of [
  { name: 'mobile', width: 390, height: 844 },
  { name: 'tablet', width: 820, height: 1180 },
]) {
  test.describe(`DEF-03 navigation drawer (${viewport.name})`, () => {
    test.use({ viewport: { width: viewport.width, height: viewport.height } });

    test('drawer sits above its scrim and its links take real pointer clicks', async ({ page }) => {
      await stubSession(page, false);
      await openSignInDrawer(page);
      const drawer = page.locator('#cp-nav-drawer');

      const trackLink = drawer.getByRole('link', { name: 'Track complaint' });
      expect(await topmostIsInside(page, '#cp-nav-drawer a[href="/track"]', '#cp-nav-drawer')).toBe(
        true,
      );

      // The scrim still covers the page behind the drawer.
      const behind = await page.evaluate(() => {
        const hit = document.elementFromPoint(window.innerWidth - 5, window.innerHeight / 2);
        return hit?.classList.contains('cp-drawer-scrim') ?? false;
      });
      expect(behind).toBe(true);

      await trackLink.click({ timeout: 5_000 });
      await expect(page).toHaveURL(/\/track$/);
      await expect(drawer).toBeHidden();
    });

    test('Escape closes the drawer and returns focus to Menu', async ({ page }) => {
      await stubSession(page, false);
      await openSignInDrawer(page);
      await page.keyboard.press('Escape');
      await expect(page.locator('#cp-nav-drawer')).toBeHidden();
      await expect(page.locator(menuButton)).toBeFocused();
    });

    test('clicking the scrim closes the drawer', async ({ page }) => {
      await stubSession(page, false);
      await openSignInDrawer(page);
      await page.mouse.click(viewport.width - 5, viewport.height / 2);
      await expect(page.locator('#cp-nav-drawer')).toBeHidden();
    });
  });
}

test.describe('DEF-03 desktop navigation is unaffected', () => {
  test.use({ viewport: { width: 1366, height: 900 } });

  test('sidebar shows without a menu button and its links work', async ({ page }) => {
    await stubSession(page, false);
    await page.goto('/sign-in');
    await expect(page.locator(menuButton)).toBeHidden();
    await page.locator('.cp-nav--sidebar').getByRole('link', { name: 'Track complaint' }).click();
    await expect(page).toHaveURL(/\/track$/);
  });
});

test.describe('DEF-05 map controls stay beneath dialogs', () => {
  test('delete dialog covers the Leaflet zoom controls', async ({ page }) => {
    await stubSession(page, true);
    await page.route('**/api/v1/complaints/11', (route) =>
      route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          id: 11,
          reference: 'CP-E2E-011',
          title: 'Map stacking report',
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
          description: 'Detail description for stacking coverage.',
          latitude: 26.9124,
          longitude: 75.7873,
          reportedBy: 'YOU',
          resolvedAt: null,
          closedAt: null,
          evidence: [],
          timeline: [],
          actions: ['delete'],
        }),
      }),
    );

    await page.goto('/complaints/11');
    await expect(page.locator('.leaflet-control-zoom-in')).toBeVisible();
    // With no dialog open the controls are reachable.
    expect(await topmostIsInside(page, '.leaflet-control-zoom-in', '.leaflet-control')).toBe(true);

    await page
      .getByRole('button', { name: /Delete report/i })
      .first()
      .click();
    await expect(page.locator('.cp-dialog')).toBeVisible();
    expect(await topmostIsInside(page, '.leaflet-control-zoom-in', '.cp-dialog-root')).toBe(true);

    await page.keyboard.press('Escape');
    await expect(page.locator('.cp-dialog')).toBeHidden();
    expect(await topmostIsInside(page, '.leaflet-control-zoom-in', '.leaflet-control')).toBe(true);
  });
});
