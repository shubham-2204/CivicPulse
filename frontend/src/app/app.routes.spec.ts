import { TRD_ROUTE_PATHS, routes } from './app.routes';
import { PUBLIC_ROUTES } from './features/public/public.routes';
import { AUTH_ROUTES } from './features/auth/auth.routes';
import { REPORTING_ROUTES } from './features/reporting/reporting.routes';
import { COMPLAINTS_ROUTES } from './features/complaints/complaints.routes';
import { COMMUNITY_ROUTES } from './features/community/community.routes';
import { INSIGHTS_ROUTES } from './features/insights/insights.routes';
import { ADMIN_ROUTES } from './features/admin/admin.routes';
import { OFFICER_ROUTES } from './features/officer/officer.routes';
import { ACCOUNT_ROUTES } from './features/account/account.routes';
import { ERRORS_ROUTES } from './features/errors/errors.routes';

describe('app routes (IMP-089)', () => {
  it('declares lazy feature loaders for the TRD §7.2 table', () => {
    expect(routes.length).toBe(10);
    for (const route of routes) {
      expect(route.loadChildren).toBeTypeOf('function');
    }
  });

  it('covers every TRD §7.2 path', () => {
    const configured = new Set<string>([
      ...PUBLIC_ROUTES.map((r) => (r.path === '' ? '/' : `/${r.path}`)),
      ...AUTH_ROUTES.map((r) => `/${r.path}`),
      ...REPORTING_ROUTES.map((r) => `/${r.path}`),
      ...COMPLAINTS_ROUTES.map((r) => `/${r.path}`),
      ...COMMUNITY_ROUTES.map((r) => `/${r.path}`),
      ...INSIGHTS_ROUTES.map((r) => `/${r.path}`),
      ...ADMIN_ROUTES.map((r) => `/${r.path}`),
      ...OFFICER_ROUTES.map((r) => `/${r.path}`),
      ...ACCOUNT_ROUTES.map((r) => `/${r.path}`),
      ...ERRORS_ROUTES.map((r) => (r.path === '**' ? '**' : `/${r.path}`)),
    ]);

    for (const path of TRD_ROUTE_PATHS) {
      expect(configured.has(path), path).toBe(true);
    }
  });
});
