import type { Page } from '@playwright/test';

/** Fails the calling test when the page reports a CSP violation (TRD §27.6). */
export function attachCspViolationListener(page: Page): () => string[] {
  const violations: string[] = [];

  page.on('console', (message) => {
    if (message.type() === 'error' && /content security policy/i.test(message.text())) {
      violations.push(message.text());
    }
  });

  page.on('pageerror', (error) => {
    if (/content security policy/i.test(error.message)) {
      violations.push(error.message);
    }
  });

  return () => violations;
}
