import { Routes } from '@angular/router';
import { authGuard } from '../../core/guards/auth.guard';

export const ACCOUNT_ROUTES: Routes = [
  {
    path: 'account',
    canActivate: [authGuard],
    loadComponent: () => import('./account-page.component').then((m) => m.AccountPageComponent),
    data: { title: 'Account' },
  },
];
