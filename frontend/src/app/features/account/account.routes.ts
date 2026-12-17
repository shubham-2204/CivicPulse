import { Routes } from '@angular/router';
import { authGuard } from '../../core/guards/auth.guard';
import { ScreenPlaceholderComponent } from '../../shared/screen-placeholder.component';

export const ACCOUNT_ROUTES: Routes = [
  {
    path: 'account',
    canActivate: [authGuard],
    component: ScreenPlaceholderComponent,
    data: { title: 'Account' },
  },
];
