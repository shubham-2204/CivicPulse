import { Routes } from '@angular/router';
import { visitorOnlyGuard } from '../../core/guards/visitor-only.guard';

export const AUTH_ROUTES: Routes = [
  {
    path: 'register',
    canActivate: [visitorOnlyGuard],
    loadComponent: () =>
      import('./register-page.component').then((m) => m.RegisterPageComponent),
    data: { title: 'Register' },
  },
  {
    path: 'sign-in',
    canActivate: [visitorOnlyGuard],
    loadComponent: () => import('./sign-in-page.component').then((m) => m.SignInPageComponent),
    data: { title: 'Sign in' },
  },
];
