import { Routes } from '@angular/router';
import { roleGuard } from '../../core/guards/role.guard';
import { ScreenPlaceholderComponent } from '../../shared/screen-placeholder.component';

export const ADMIN_ROUTES: Routes = [
  {
    path: 'admin/dashboard',
    canActivate: [roleGuard('ADMINISTRATOR')],
    component: ScreenPlaceholderComponent,
    data: { title: 'Administrator dashboard' },
  },
  {
    path: 'admin/reports',
    canActivate: [roleGuard('ADMINISTRATOR')],
    component: ScreenPlaceholderComponent,
    data: { title: 'All reports' },
  },
  {
    path: 'admin/officers',
    canActivate: [roleGuard('ADMINISTRATOR')],
    component: ScreenPlaceholderComponent,
    data: { title: 'Officers' },
  },
];
