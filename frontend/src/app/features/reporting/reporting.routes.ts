import { Routes } from '@angular/router';
import { roleGuard } from '../../core/guards/role.guard';
import { ScreenPlaceholderComponent } from '../../shared/screen-placeholder.component';

export const REPORTING_ROUTES: Routes = [
  {
    path: 'report',
    canActivate: [roleGuard('CITIZEN')],
    component: ScreenPlaceholderComponent,
    data: { title: 'Report an issue' },
  },
];
