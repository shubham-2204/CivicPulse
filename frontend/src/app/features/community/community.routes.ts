import { Routes } from '@angular/router';
import { authGuard } from '../../core/guards/auth.guard';
import { ScreenPlaceholderComponent } from '../../shared/screen-placeholder.component';

export const COMMUNITY_ROUTES: Routes = [
  {
    path: 'community',
    canActivate: [authGuard],
    component: ScreenPlaceholderComponent,
    data: { title: 'Community' },
  },
  {
    path: 'community/map',
    canActivate: [authGuard],
    component: ScreenPlaceholderComponent,
    data: { title: 'Community map' },
  },
  {
    path: 'community/issues/:id',
    canActivate: [authGuard],
    component: ScreenPlaceholderComponent,
    data: { title: 'Community issue' },
  },
];
