import { Routes } from '@angular/router';
import { ErrorPageComponent } from './error-page.component';

export const ERRORS_ROUTES: Routes = [
  { path: 'error/:kind', component: ErrorPageComponent },
  { path: '**', component: ErrorPageComponent, data: { kind: 'page-not-found' } },
];
