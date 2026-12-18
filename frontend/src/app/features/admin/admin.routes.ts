import { Routes } from '@angular/router';
import { roleGuard } from '../../core/guards/role.guard';
import { AdminDashboardPageComponent } from './admin-dashboard-page.component';
import { AdminReportsPageComponent } from './admin-reports-page.component';
import { OfficersPageComponent } from './officers-page.component';

export const ADMIN_ROUTES: Routes = [
  {
    path: 'admin/dashboard',
    canActivate: [roleGuard('ADMINISTRATOR')],
    component: AdminDashboardPageComponent,
  },
  {
    path: 'admin/reports',
    canActivate: [roleGuard('ADMINISTRATOR')],
    component: AdminReportsPageComponent,
  },
  {
    path: 'admin/officers',
    canActivate: [roleGuard('ADMINISTRATOR')],
    component: OfficersPageComponent,
  },
];
