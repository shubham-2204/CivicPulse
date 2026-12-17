import { Routes } from '@angular/router';
import { authGuard } from '../../core/guards/auth.guard';
import { roleGuard } from '../../core/guards/role.guard';
import { ScreenPlaceholderComponent } from '../../shared/screen-placeholder.component';

export const COMPLAINTS_ROUTES: Routes = [
  {
    path: 'reports',
    canActivate: [roleGuard('CITIZEN')],
    component: ScreenPlaceholderComponent,
    data: { title: 'My reports' },
  },
  {
    path: 'complaints/:id',
    canActivate: [authGuard],
    component: ScreenPlaceholderComponent,
    data: { title: 'Complaint detail' },
  },
];
