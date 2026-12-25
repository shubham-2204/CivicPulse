import { defineConfig, devices } from '@playwright/test';

/**
 * Playwright 1.66.0 — Chromium plus Firefox and Edge channels (TRD §27.6 / IMP-101).
 * Smoke journey fails on any CSP violation.
 */
export default defineConfig({
  testDir: './e2e/mocked',
  fullyParallel: true,
  forbidOnly: !!process.env['CI'],
  retries: process.env['CI'] ? 1 : 0,
  reporter: [['list'], ['html', { open: 'never' }]],
  use: {
    baseURL: process.env['CP_E2E_BASE_URL'] ?? 'https://localhost:4203',
    ignoreHTTPSErrors: true,
    trace: 'on-first-retry',
  },
  projects: [
    { name: 'chromium', use: { ...devices['Desktop Chrome'] } },
    { name: 'firefox', use: { ...devices['Desktop Firefox'] } },
    {
      name: 'edge',
      use: { ...devices['Desktop Edge'], channel: 'msedge' },
    },
  ],
  webServer: process.env['CP_E2E_BASE_URL']
    ? undefined
    : {
        command: 'npm run start -- --host 127.0.0.1',
        url: 'https://127.0.0.1:4203',
        reuseExistingServer: !process.env['CI'],
        ignoreHTTPSErrors: true,
        timeout: 120_000,
      },
});
