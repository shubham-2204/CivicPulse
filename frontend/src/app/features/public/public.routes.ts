import { Routes } from '@angular/router';

export const PUBLIC_ROUTES: Routes = [
  {
    path: '',
    pathMatch: 'full',
    loadComponent: () => import('./home-page.component').then((m) => m.HomePageComponent),
  },
  {
    path: 'track',
    loadComponent: () => import('./track-page.component').then((m) => m.TrackPageComponent),
  },
  {
    path: 'track/:reference',
    loadComponent: () => import('./track-page.component').then((m) => m.TrackPageComponent),
  },
];
