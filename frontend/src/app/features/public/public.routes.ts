import { Routes } from '@angular/router';
import { HomePageComponent } from './home-page.component';
import { TrackPageComponent } from './track-page.component';

export const PUBLIC_ROUTES: Routes = [
  { path: '', component: HomePageComponent, data: { title: 'Home' } },
  { path: 'track', component: TrackPageComponent, data: { title: 'Track a report' } },
  {
    path: 'track/:reference',
    component: TrackPageComponent,
    data: { title: 'Track a report' },
  },
];
