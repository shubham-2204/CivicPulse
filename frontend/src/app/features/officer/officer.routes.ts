import { Routes } from '@angular/router';
import { roleGuard } from '../../core/guards/role.guard';

export const OFFICER_ROUTES: Routes = [
  {
    path: 'dashboard',
    canActivate: [roleGuard('OFFICER')],
    loadComponent: () =>
      import('./officer-dashboard-page.component').then((m) => m.OfficerDashboardPageComponent),
  },
  {
    path: 'work',
    canActivate: [roleGuard('OFFICER')],
    loadComponent: () =>
      import('./officer-work-page.component').then((m) => m.OfficerWorkPageComponent),
  },
];
