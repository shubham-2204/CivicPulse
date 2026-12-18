import { Routes } from '@angular/router';
import { roleGuard } from '../../core/guards/role.guard';
import { OfficerDashboardPageComponent } from './officer-dashboard-page.component';
import { OfficerWorkPageComponent } from './officer-work-page.component';

export const OFFICER_ROUTES: Routes = [
  {
    path: 'officer/dashboard',
    canActivate: [roleGuard('OFFICER')],
    component: OfficerDashboardPageComponent,
  },
  {
    path: 'officer/work',
    canActivate: [roleGuard('OFFICER')],
    component: OfficerWorkPageComponent,
  },
];
