import { Routes } from '@angular/router';
import { authGuard } from '../../core/guards/auth.guard';
import { CommunityIssuePageComponent } from './community-issue-page.component';
import { CommunityPageComponent } from './community-page.component';

export const COMMUNITY_ROUTES: Routes = [
  {
    path: 'community',
    canActivate: [authGuard],
    component: CommunityPageComponent,
  },
  {
    path: 'community/map',
    canActivate: [authGuard],
    component: CommunityPageComponent,
  },
  {
    path: 'community/issues/:id',
    canActivate: [authGuard],
    component: CommunityIssuePageComponent,
  },
];
