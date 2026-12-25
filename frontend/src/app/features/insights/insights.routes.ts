import { Routes } from '@angular/router';
import { authGuard } from '../../core/guards/auth.guard';

export const INSIGHTS_ROUTES: Routes = [
  {
    path: 'insights',
    canActivate: [authGuard],
    loadComponent: () => import('./insights-page.component').then((m) => m.InsightsPageComponent),
    data: { title: 'Insights' },
  },
];
