import { Routes } from '@angular/router';
import { authGuard } from '../../core/guards/auth.guard';
import { ScreenPlaceholderComponent } from '../../shared/screen-placeholder.component';

export const INSIGHTS_ROUTES: Routes = [
  {
    path: 'insights',
    canActivate: [authGuard],
    component: ScreenPlaceholderComponent,
    data: { title: 'Insights' },
  },
];
