import { Routes } from '@angular/router';
import { roleGuard } from '../../core/guards/role.guard';

export const REPORTING_ROUTES: Routes = [
  {
    path: 'report',
    canActivate: [roleGuard('CITIZEN')],
    loadComponent: () => import('./report-page.component').then((m) => m.ReportPageComponent),
    data: { title: 'Report an issue' },
  },
];
