import { Routes } from '@angular/router';
import { ScreenPlaceholderComponent } from '../../shared/screen-placeholder.component';

export const PUBLIC_ROUTES: Routes = [
  { path: '', component: ScreenPlaceholderComponent, data: { title: 'Home' } },
  { path: 'track', component: ScreenPlaceholderComponent, data: { title: 'Track a report' } },
  {
    path: 'track/:reference',
    component: ScreenPlaceholderComponent,
    data: { title: 'Track a report' },
  },
];
