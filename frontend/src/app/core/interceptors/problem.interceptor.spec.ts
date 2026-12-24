import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { provideRouter, Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ApiProblemError } from '../contracts/problem';
import { SessionService } from '../session/session.service';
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

  const SIGN_IN = 'sign-in';

  // [status, body, error kind | SIGN_IN | null]
  const outcomes: [number, string | object, string | null][] = [
    [400, { status: 400, code: 'VALIDATION_FAILED' }, null],
    [400, { status: 400 }, null],
    [401, { status: 401, code: 'AUTH_REQUIRED' }, SIGN_IN],
    [401, { status: 401, code: 'INVALID_CREDENTIALS' }, null],
    [401, { status: 401 }, SIGN_IN],
    [403, { status: 403, code: 'ROLE_NOT_ALLOWED' }, 'wrong-role'],
    [403, { status: 403, code: 'REPORT_NOT_AVAILABLE' }, 'report-not-available'],
    [403, { status: 403, code: 'CSRF_INVALID' }, 'request-not-verified'],
    [403, { status: 403 }, null],
    [404, { status: 404, code: 'PAGE_NOT_FOUND' }, 'page-not-found'],
    [404, { status: 404, code: { value: 'PAGE_NOT_FOUND' } }, 'page-not-found'],
    [404, { status: 404, code: 'REPORT_NOT_FOUND' }, 'report-missing'],
    [404, { status: 404, code: 'TRACKING_NOT_FOUND' }, 'report-missing'],
    [404, { status: 404 }, 'page-not-found'],
    [405, { status: 405, code: 'EDIT_NOT_ALLOWED' }, null],
    [409, { status: 409, code: 'STATUS_CONFLICT' }, 'status-conflict'],
    [409, { status: 409, code: 'ASSIGN_STATUS_CONFLICT' }, 'status-conflict'],
    [409, { status: 409, code: 'REJECT_STATUS_CONFLICT' }, 'status-conflict'],
    [409, { status: 409, code: 'SUPPORT_INACTIVE' }, 'status-conflict'],
    [413, { status: 413, code: 'PAYLOAD_TOO_LARGE' }, 'upload-too-large'],
    [413, { status: 413, code: 'PHOTO_TOO_LARGE' }, 'upload-too-large'],
    [413, { status: 413 }, 'upload-too-large'],
    [422, { status: 422 }, null],
    [429, { status: 429 }, null],
    [500, { status: 500, code: 'INTERNAL_ERROR' }, 'other-failure'],
    [500, 'plain text failure', 'other-failure'],
    [503, { status: 503, code: 'SERVICE_UNAVAILABLE' }, 'service-unavailable'],
    [503, { status: 503 }, 'service-unavailable'],
  ];

  async function respond(
    status: number,
    body: string | object,
    handled: boolean,
  ): Promise<unknown> {
    const pending = firstValueFrom(http.get('/api/v1/x')).catch((error: unknown) => {
      if (handled) {
        markProblemHandled(error);
      }
      return error;
    });
    httpMock.expectOne('/api/v1/x').flush(body, { status, statusText: 'Status' });
    const error = await pending;
    await flushMicrotasks();
    return error;
  }

  it.each(outcomes)('maps unhandled %i %j to %s', async (status, body, outcome) => {
    const session = TestBed.inject(SessionService);
    const error = await respond(status, body, false);

    expect(error).toBeInstanceOf(ApiProblemError);
    if (outcome === SIGN_IN) {
      expect(session.clear).toHaveBeenCalledTimes(1);
      expect(router.navigate).toHaveBeenCalledExactlyOnceWith(['/sign-in'], {
        queryParams: { expired: '1' },
      });
    } else if (outcome === null) {
      expect(session.clear).not.toHaveBeenCalled();
      expect(router.navigate).not.toHaveBeenCalled();
    } else {
      expect(session.clear).not.toHaveBeenCalled();
      expect(router.navigate).toHaveBeenCalledExactlyOnceWith(['/error', outcome]);
    }
  });

  it.each(outcomes)('maps handled %i %j to %s only for sign-in', async (status, body, outcome) => {
    const session = TestBed.inject(SessionService);
    await respond(status, body, true);

    if (outcome === SIGN_IN) {
      expect(session.clear).toHaveBeenCalledTimes(1);
      expect(router.navigate).toHaveBeenCalledExactlyOnceWith(['/sign-in'], {
        queryParams: { expired: '1' },
      });
    } else {
      expect(session.clear).not.toHaveBeenCalled();
      expect(router.navigate).not.toHaveBeenCalled();
    }
  });
});
