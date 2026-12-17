import { Routes } from '@angular/router';
import { roleGuard } from '../../core/guards/role.guard';
import { ScreenPlaceholderComponent } from '../../shared/screen-placeholder.component';

export const OFFICER_ROUTES: Routes = [
  {
    path: 'officer/dashboard',
    canActivate: [roleGuard('OFFICER')],
    component: ScreenPlaceholderComponent,
    data: { title: 'Officer dashboard' },
  },
  {
    path: 'officer/work',
    canActivate: [roleGuard('OFFICER')],
    component: ScreenPlaceholderComponent,
    data: { title: 'My work' },
  },
];
