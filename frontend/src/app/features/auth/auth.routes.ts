import { Routes } from '@angular/router';
import { visitorOnlyGuard } from '../../core/guards/visitor-only.guard';
import { ScreenPlaceholderComponent } from '../../shared/screen-placeholder.component';

export const AUTH_ROUTES: Routes = [
  {
    path: 'register',
    canActivate: [visitorOnlyGuard],
    component: ScreenPlaceholderComponent,
    data: { title: 'Register' },
  },
  {
    path: 'sign-in',
    canActivate: [visitorOnlyGuard],
    component: ScreenPlaceholderComponent,
    data: { title: 'Sign in' },
  },
];
