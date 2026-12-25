import { Routes } from '@angular/router';
import { authGuard } from '../../core/guards/auth.guard';

export const COMMUNITY_ROUTES: Routes = [
  {
    path: '',
    pathMatch: 'full',
    canActivate: [authGuard],
    loadComponent: () => import('./community-page.component').then((m) => m.CommunityPageComponent),
  },
  {
    path: 'map',
    canActivate: [authGuard],
    loadComponent: () => import('./community-page.component').then((m) => m.CommunityPageComponent),
  },
  {
    path: 'issues/:id',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./community-issue-page.component').then((m) => m.CommunityIssuePageComponent),
  },
];
