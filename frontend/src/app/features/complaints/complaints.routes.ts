import { Routes } from '@angular/router';
import { authGuard } from '../../core/guards/auth.guard';
import { roleGuard } from '../../core/guards/role.guard';

export const COMPLAINTS_ROUTES: Routes = [
  {
    path: 'reports',
    canActivate: [roleGuard('CITIZEN')],
    loadComponent: () =>
      import('./my-reports-page.component').then((m) => m.MyReportsPageComponent),
    data: { title: 'My reports' },
  },
  {
    path: 'complaints/:id',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./complaint-detail-page.component').then((m) => m.ComplaintDetailPageComponent),
    data: { title: 'Complaint detail' },
  },
];
