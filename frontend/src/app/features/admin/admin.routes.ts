import { Routes } from '@angular/router';
import { roleGuard } from '../../core/guards/role.guard';

export const ADMIN_ROUTES: Routes = [
  {
    path: 'dashboard',
    canActivate: [roleGuard('ADMINISTRATOR')],
    loadComponent: () =>
      import('./admin-dashboard-page.component').then((m) => m.AdminDashboardPageComponent),
  },
  {
    path: 'reports',
    canActivate: [roleGuard('ADMINISTRATOR')],
    loadComponent: () =>
      import('./admin-reports-page.component').then((m) => m.AdminReportsPageComponent),
  },
  {
    path: 'officers',
    canActivate: [roleGuard('ADMINISTRATOR')],
    loadComponent: () => import('./officers-page.component').then((m) => m.OfficersPageComponent),
  },
];
