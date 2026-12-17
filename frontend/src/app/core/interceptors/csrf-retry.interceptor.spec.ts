import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { provideRouter } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { csrfRetryInterceptor } from './csrf-retry.interceptor';
import { problemInterceptor } from './problem.interceptor';

describe('csrfRetryInterceptor (IMP-088)', () => {
  let http: HttpClient;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideRouter([]),
        provideHttpClient(withInterceptors([problemInterceptor, csrfRetryInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('retries once after CSRF_INVALID by refreshing session', async () => {
    const pending = firstValueFrom(http.post('/api/v1/auth/register', { email: 'a@b.co' }));

    const first = httpMock.expectOne('/api/v1/auth/register');
    first.flush(
      { status: 403, code: 'CSRF_INVALID', detail: 'csrf' },
      { status: 403, statusText: 'Forbidden' },
    );

    const session = httpMock.expectOne('/api/v1/session');
    session.flush({
      authenticated: false,
      sessionExpired: false,
      user: null,
      preferences: { language: 'en', theme: 'system' },
      city: { name: 'Jaipur', centre: { lat: 0, lon: 0 }, defaultRadiusKm: 5 },
      maps: {
        street: { urlTemplate: 'https://x/{z}/{x}/{y}.png', attribution: 'a', maxZoom: 19 },
        satellite: { urlTemplate: 'https://y/{z}/{y}/{x}', attribution: 'b', maxZoom: 19 },
      },
      limits: { passwordMinLength: 10 },
      demo: null,
    });

    const retry = httpMock.expectOne('/api/v1/auth/register');
    expect(retry.request.headers.has('X-CP-CSRF-Retry')).toBe(true);
    retry.flush({ next: '/' }, { status: 201, statusText: 'Created' });

    await expect(pending).resolves.toEqual({ next: '/' });
  });
});
