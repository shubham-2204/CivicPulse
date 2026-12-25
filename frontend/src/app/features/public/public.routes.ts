import { Routes } from '@angular/router';

export const PUBLIC_ROUTES: Routes = [
  {
    path: '',
    pathMatch: 'full',
    loadComponent: () => import('./home-page.component').then((m) => m.HomePageComponent),
    data: { title: 'Home' },
  },
  {
    path: 'track',
    loadComponent: () => import('./track-page.component').then((m) => m.TrackPageComponent),
    data: { title: 'Track a report' },
  },
  {
    path: 'track/:reference',
    loadComponent: () => import('./track-page.component').then((m) => m.TrackPageComponent),
    data: { title: 'Track a report' },
  },
];
