import { Routes } from '@angular/router';
import { authGuard } from '../../core/guards/auth.guard';
import { InsightsPageComponent } from './insights-page.component';

export const INSIGHTS_ROUTES: Routes = [
  {
    path: 'insights',
    canActivate: [authGuard],
    component: InsightsPageComponent,
    data: { title: 'Insights' },
  },
];
