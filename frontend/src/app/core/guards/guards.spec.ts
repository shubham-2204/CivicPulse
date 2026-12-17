import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { CanActivateFn, provideRouter, Router } from '@angular/router';
import { authGuard } from './auth.guard';
import { roleGuard } from './role.guard';
import { visitorOnlyGuard } from './visitor-only.guard';
import { SessionService } from '../session.service';

interface SessionStub {
  authenticated: ReturnType<typeof signal<boolean>>;
  sessionExpired: ReturnType<typeof signal<boolean>>;
  user: ReturnType<typeof signal<{ displayName: string; role: string; landingPath: string } | null>>;
  landingPath: ReturnType<typeof signal<string>>;
}

function makeSession(overrides: Partial<{
  authenticated: boolean;
  sessionExpired: boolean;
  role: string | null;
  landingPath: string;
}> = {}): SessionStub {
  const authenticated = signal(overrides.authenticated ?? false);
  const sessionExpired = signal(overrides.sessionExpired ?? false);
  const landingPath = signal(overrides.landingPath ?? '/');
  const user = signal(
    overrides.role
      ? {
          displayName: 'Test',
          role: overrides.role,
          landingPath: overrides.landingPath ?? '/',
        }
      : null,
  );
  return { authenticated, sessionExpired, user, landingPath };
}

describe('route guards (IMP-089)', () => {
  let session: SessionStub;
  let router: Router;

  beforeEach(() => {
    session = makeSession();
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideRouter([]),
        { provide: SessionService, useValue: session },
      ],
    });
    router = TestBed.inject(Router);
  });

  async function run(guard: CanActivateFn): Promise<unknown> {
    return TestBed.runInInjectionContext(() => guard({} as never, {} as never));
  }

  describe('authGuard', () => {
    it('allows authenticated users', async () => {
      session.authenticated.set(true);
      expect(await run(authGuard)).toBe(true);
    });

    it('sends visitors to /sign-in', async () => {
      const result = await run(authGuard);
      expect(result).toEqual(router.createUrlTree(['/sign-in']));
    });

    it('sends expired sessions to /sign-in?expired=1', async () => {
      session.sessionExpired.set(true);
      const result = await run(authGuard);
      expect(result).toEqual(
        router.createUrlTree(['/sign-in'], { queryParams: { expired: '1' } }),
      );
    });
  });

  describe('roleGuard', () => {
    it('allows the matching role', async () => {
      session.authenticated.set(true);
      session.user.set({ displayName: 'A', role: 'CITIZEN', landingPath: '/community' });
      expect(await run(roleGuard('CITIZEN'))).toBe(true);
    });

    it('sends the wrong role to /error/wrong-role', async () => {
      session.authenticated.set(true);
      session.user.set({ displayName: 'O', role: 'OFFICER', landingPath: '/officer/dashboard' });
      const result = await run(roleGuard('CITIZEN'));
      expect(result).toEqual(router.createUrlTree(['/error', 'wrong-role']));
    });

    it('treats unauthenticated callers like authGuard', async () => {
      session.sessionExpired.set(true);
      const result = await run(roleGuard('ADMINISTRATOR'));
      expect(result).toEqual(
        router.createUrlTree(['/sign-in'], { queryParams: { expired: '1' } }),
      );
    });
  });

  describe('visitorOnlyGuard', () => {
    it('allows visitors', async () => {
      expect(await run(visitorOnlyGuard)).toBe(true);
    });

    it('redirects signed-in users to a safe landing path', async () => {
      session.authenticated.set(true);
      session.landingPath.set('/community');
      session.user.set({ displayName: 'C', role: 'CITIZEN', landingPath: '/community' });
      const result = await run(visitorOnlyGuard);
      expect(String(result)).toBe('/community');
    });

    it('falls back to / for unsafe landing paths', async () => {
      session.authenticated.set(true);
      session.landingPath.set('https://evil.example');
      const result = await run(visitorOnlyGuard);
      expect(String(result)).toBe('/');
    });
  });
});
