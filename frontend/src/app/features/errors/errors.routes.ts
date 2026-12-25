import { Routes } from '@angular/router';

export const ERRORS_ROUTES: Routes = [
  {
    path: ':kind',
    loadComponent: () => import('./error-page.component').then((m) => m.ErrorPageComponent),
  },
];
