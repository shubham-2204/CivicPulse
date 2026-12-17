import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { provideRouter, Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ApiProblemError } from '../contracts/problem';
import { SessionService } from '../session.service';
import { markProblemHandled, problemInterceptor } from './problem.interceptor';

function flushMicrotasks(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve, 0));
}

describe('problemInterceptor (IMP-088)', () => {
  let http: HttpClient;
  let httpMock: HttpTestingController;
  let router: Router;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideRouter([
          { path: 'sign-in', children: [] },
          { path: 'error/:kind', children: [] },
        ]),
        provideHttpClient(withInterceptors([problemInterceptor])),
        provideHttpClientTesting(),
        {
          provide: SessionService,
          useValue: { clear: vi.fn() },
        },
      ],
    });
    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('clears session and navigates to sign-in on 401 AUTH_REQUIRED', async () => {
    const session = TestBed.inject(SessionService);
    const pending = firstValueFrom(http.get('/api/v1/x')).catch((e) => e);
    const req = httpMock.expectOne('/api/v1/x');
    req.flush(
      { status: 401, code: 'AUTH_REQUIRED', detail: 'expired' },
      { status: 401, statusText: 'Unauthorized' },
    );
    const error = await pending;
    expect(error).toBeInstanceOf(ApiProblemError);
    expect(session.clear).toHaveBeenCalled();
    expect(router.navigate).toHaveBeenCalledWith(['/sign-in'], {
      queryParams: { expired: '1' },
    });
  });

  it('keeps INVALID_CREDENTIALS on the form without session clear', async () => {
    const session = TestBed.inject(SessionService);
    const pending = firstValueFrom(http.post('/api/v1/auth/login', {})).catch((e) => e);
    httpMock
      .expectOne('/api/v1/auth/login')
      .flush(
        { status: 401, code: 'INVALID_CREDENTIALS' },
        { status: 401, statusText: 'Unauthorized' },
      );
    const error = await pending;
    await flushMicrotasks();
    expect(error).toBeInstanceOf(ApiProblemError);
    expect(session.clear).not.toHaveBeenCalled();
    expect(router.navigate).not.toHaveBeenCalled();
  });

  it('routes unhandled 403 ROLE_NOT_ALLOWED to SCR-17 kind', async () => {
    const pending = firstValueFrom(http.get('/api/v1/x')).catch((e) => e);
    httpMock
      .expectOne('/api/v1/x')
      .flush({ status: 403, code: 'ROLE_NOT_ALLOWED' }, { status: 403, statusText: 'Forbidden' });
    await pending;
    await flushMicrotasks();
    expect(router.navigate).toHaveBeenCalledWith(['/error', 'wrong-role']);
  });

  it('skips SCR-17 when the caller marks the problem handled', async () => {
    const pending = firstValueFrom(http.get('/api/v1/x')).catch((error: unknown) => {
      markProblemHandled(error);
      return error;
    });
    httpMock
      .expectOne('/api/v1/x')
      .flush({ status: 403, code: 'ROLE_NOT_ALLOWED' }, { status: 403, statusText: 'Forbidden' });
    await pending;
    await flushMicrotasks();
    expect(router.navigate).not.toHaveBeenCalledWith(['/error', 'wrong-role']);
  });
});
