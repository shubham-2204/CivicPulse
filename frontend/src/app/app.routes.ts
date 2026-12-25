import { Routes } from '@angular/router';
import { ACCOUNT_ROUTES } from './features/account/account.routes';
import { AUTH_ROUTES } from './features/auth/auth.routes';
import { COMPLAINTS_ROUTES } from './features/complaints/complaints.routes';
import { INSIGHTS_ROUTES } from './features/insights/insights.routes';
import { PUBLIC_ROUTES } from './features/public/public.routes';
import { REPORTING_ROUTES } from './features/reporting/reporting.routes';

function notFoundRoute(): Routes[number] {
  return {
    path: '**',
    loadComponent: () =>
      import('./features/errors/error-page.component').then((m) => m.ErrorPageComponent),
    data: { kind: 'page-not-found' },
  };
}

/**
 * Application URL table. Prefixed features lazy-load by path; other screens
 * use explicit paths. The wildcard stays last.
 */
export const routes: Routes = [
  ...PUBLIC_ROUTES,
  ...AUTH_ROUTES,
  ...REPORTING_ROUTES,
  ...COMPLAINTS_ROUTES,
  {
    path: 'community',
    loadChildren: () =>
      import('./features/community/community.routes').then((m) => [
        ...m.COMMUNITY_ROUTES,
        notFoundRoute(),
      ]),
  },
  ...INSIGHTS_ROUTES,
  {
    path: 'admin',
    loadChildren: () =>
      import('./features/admin/admin.routes').then((m) => [...m.ADMIN_ROUTES, notFoundRoute()]),
  },
  {
    path: 'officer',
    loadChildren: () =>
      import('./features/officer/officer.routes').then((m) => [
        ...m.OFFICER_ROUTES,
        notFoundRoute(),
      ]),
  },
  ...ACCOUNT_ROUTES,
  {
    path: 'error',
    loadChildren: () =>
      import('./features/errors/errors.routes').then((m) => [...m.ERRORS_ROUTES, notFoundRoute()]),
  },
  notFoundRoute(),
];

/** Paths required by TRD §7.2 (inspection helper for tests). */
export const TRD_ROUTE_PATHS = [
  '/',
  '/track',
  '/track/:reference',
  '/register',
  '/sign-in',
  '/report',
  '/reports',
  '/complaints/:id',
  '/community',
  '/community/map',
  '/community/issues/:id',
  '/insights',
  '/admin/dashboard',
  '/admin/reports',
  '/admin/officers',
  '/officer/dashboard',
  '/officer/work',
  '/account',
  '/error/:kind',
  '**',
] as const;
