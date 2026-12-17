import { expect, test } from '@playwright/test';

test.describe('shell smoke (IMP-101)', () => {
  test('loads the application shell without CSP violations', async ({ page }) => {
    const cspViolations: string[] = [];
    page.on('console', (message) => {
      if (message.type() === 'error' && /content security policy/i.test(message.text())) {
        cspViolations.push(message.text());
      }
    });
    page.on('pageerror', (error) => {
      if (/content security policy/i.test(error.message)) {
        cspViolations.push(error.message);
      }
    });

    await page.goto('/');
    await expect(page.locator('cp-shell')).toBeVisible();
    await expect(page.locator('.cp-utility-bar')).toBeVisible();
    await expect(page.locator('main#main-content')).toBeVisible();
    await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
    expect(cspViolations, cspViolations.join('\n')).toEqual([]);
  });
});
