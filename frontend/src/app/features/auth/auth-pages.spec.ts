import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { SessionService } from '../../core/session/session.service';
import { provideTestTransloco } from '../../../testing/transloco-testing';
import { RegisterPageComponent } from './register-page.component';
import { SignInPageComponent } from './sign-in-page.component';

const authI18n = {
  auth: {
    fields: {
      displayName: 'Display name',
      email: 'Email',
      password: 'Password',
      passwordConfirmation: 'Confirm password',
    },
    hints: { password: 'hint' },
    errors: {
      displayName: 'bad name',
      email: 'bad email',
      passwordRule: 'bad password',
      passwordMatch: 'no match',
      passwordRequired: 'need password',
      invalidCredentials: 'wrong',
      generic: 'generic',
    },
    register: {
      title: 'Register',
      description: 'desc',
      submit: 'Create',
      haveAccount: 'Have account',
    },
    signIn: {
      title: 'Sign in',
      description: 'desc',
      submit: 'Go',
      needAccount: 'Need',
      welcomeTitle: 'Welcome',
      welcomeBody: 'body',
      useMyLocation: 'Locate',
      locationSaved: 'saved',
      locationDenied: 'denied',
      demoLabel: 'Demo',
      demoTitle: 'Demo',
      demoPassword: 'Password {{password}}',
    },
  },
  shell: { signIn: 'Sign in', register: 'Register' },
  common: { sending: 'Sending…' },
  forms: { required: '(required)', showPassword: 'Show', hidePassword: 'Hide' },
};

describe('auth pages (IMP-119)', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        provideTestTransloco(authI18n),
        {
          provide: SessionService,
          useValue: {
            limits: signal({
              passwordMinLength: 10,
              passwordMaxLength: 72,
              passwordMaxUtf8Bytes: 72,
            }),
            demo: signal(null),
            refresh: async () => ({ user: { landingPath: '/my-reports' } }),
          },
        },
      ],
    });
  });

  it('registers and navigates to sign-in with fromRegistration state', async () => {
    const fixture = TestBed.createComponent(RegisterPageComponent);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    fixture.componentInstance.form.setValue({
      displayName: 'Ada',
      email: 'ada@example.com',
      password: 'password12',
      passwordConfirmation: 'password12',
    });

    const pending = fixture.componentInstance.submit();
    const req = http.expectOne('/api/v1/auth/register');
    expect(req.request.method).toBe('POST');
    req.flush({ next: 'SIGN_IN' }, { status: 201, statusText: 'Created' });
    await pending;

    expect(navigate).toHaveBeenCalledWith(['/sign-in'], { state: { fromRegistration: true } });
    http.verify();
  });

  it('rejects mismatched passwords on the client', () => {
    const fixture = TestBed.createComponent(RegisterPageComponent);
    fixture.detectChanges();
    fixture.componentInstance.form.setValue({
      displayName: 'Ada',
      email: 'ada@example.com',
      password: 'password12',
      passwordConfirmation: 'password99',
    });
    expect(fixture.componentInstance.form.invalid).toBe(true);
  });

  it('signs in and lands on the session landing path', async () => {
    const fixture = TestBed.createComponent(SignInPageComponent);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    const router = TestBed.inject(Router);
    const navigateByUrl = vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);

    fixture.componentInstance.form.setValue({
      email: 'ada@example.com',
      password: 'password12',
    });

    const pending = fixture.componentInstance.submit();
    const req = http.expectOne('/api/v1/auth/login');
    req.flush({ user: { displayName: 'Ada', role: 'CITIZEN', landingPath: '/my-reports' } });
    await pending;

    expect(navigateByUrl).toHaveBeenCalledWith('/my-reports');
    http.verify();
  });

  it('hides the demo sign-in box when session demo is absent', () => {
    const fixture = TestBed.createComponent(SignInPageComponent);
    fixture.detectChanges();
    const root = fixture.nativeElement as HTMLElement;
    expect(root.querySelector('.cp-auth-page__demo')).toBeNull();
  });
});

describe('sign-in demo box (IMP-164)', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        provideTestTransloco(authI18n),
        {
          provide: SessionService,
          useValue: {
            limits: signal({
              passwordMinLength: 10,
              passwordMaxLength: 72,
              passwordMaxUtf8Bytes: 72,
            }),
            demo: signal({
              password: 'CivicPulse-Demo-2026',
              accounts: [{ role: 'CITIZEN', email: 'citizen@demo.civicpulse.invalid' }],
            }),
            refresh: async () => ({ user: { landingPath: '/community' } }),
          },
        },
      ],
    });
  });

  it('shows the demo sign-in box only when demo mode is on', () => {
    const fixture = TestBed.createComponent(SignInPageComponent);
    fixture.detectChanges();
    const root = fixture.nativeElement as HTMLElement;
    expect(root.querySelector('.cp-auth-page__demo')).toBeTruthy();
    expect(root.textContent).toContain('CivicPulse-Demo-2026');
    expect(root.textContent).toContain('citizen@demo.civicpulse.invalid');
  });
});
