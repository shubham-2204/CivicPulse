import { Routes } from '@angular/router';

/**
 * TRD §7.2 route table (18 rows; last row is /error/:kind and **).
 * Query syntax (PD-01) and error-kind names (PD-02) remain provisional (AF-07).
 */
export const routes: Routes = [
  {
    path: '',
    loadChildren: () => import('./features/public/public.routes').then((m) => m.PUBLIC_ROUTES),
  },
  {
    path: '',
    loadChildren: () => import('./features/auth/auth.routes').then((m) => m.AUTH_ROUTES),
  },
  {
    path: '',
    loadChildren: () =>
      import('./features/reporting/reporting.routes').then((m) => m.REPORTING_ROUTES),
  },
  {
    path: '',
    loadChildren: () =>
      import('./features/complaints/complaints.routes').then((m) => m.COMPLAINTS_ROUTES),
  },
  {
    path: '',
    loadChildren: () =>
      import('./features/community/community.routes').then((m) => m.COMMUNITY_ROUTES),
  },
  {
    path: '',
    loadChildren: () =>
      import('./features/insights/insights.routes').then((m) => m.INSIGHTS_ROUTES),
  },
  {
    path: '',
    loadChildren: () => import('./features/admin/admin.routes').then((m) => m.ADMIN_ROUTES),
  },
  {
    path: '',
    loadChildren: () => import('./features/officer/officer.routes').then((m) => m.OFFICER_ROUTES),
  },
  {
    path: '',
    loadChildren: () => import('./features/account/account.routes').then((m) => m.ACCOUNT_ROUTES),
  },
  {
    path: '',
    loadChildren: () => import('./features/errors/errors.routes').then((m) => m.ERRORS_ROUTES),
  },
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
