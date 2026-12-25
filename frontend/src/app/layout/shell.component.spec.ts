import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { problemInterceptor } from '../core/interceptors/problem.interceptor';
import { TranslocoService } from '@jsverse/transloco';
import { CookieProbe } from '../core/preferences/cookie-probe';
import { PreferenceService } from '../core/preferences/preference.service';
import { SessionService } from '../core/session/session.service';
import { provideTestTransloco, seedTranslations } from '../../testing/transloco-testing';
import { ShellComponent } from './shell.component';

const translations = {
  app: { name: 'CivicPulse', taglineOfficial: 'Citizen grievance redressal portal' },
  role: { CITIZEN: 'Citizen', OFFICER: 'Officer', ADMINISTRATOR: 'Administrator' },
  a11y: { close: 'Close', menu: 'Menu' },
  shell: {
    utilityBar: 'Service controls',
    emergency: 'Emergency: 112',
    textSize: 'Text size',
    textSizeSmall: 'Smaller text',
    textSizeNormal: 'Normal text',
    textSizeLarge: 'Larger text',
    language: 'Language',
    langEn: 'English',
    langHi: 'हिन्दी',
    themeToLight: 'Switch to light theme',
    themeToDark: 'Switch to dark theme',
    menu: 'Menu',
    navigation: 'Main navigation',
    trackLabel: 'Track',
    trackPlaceholder: 'Reference number',
    trackAction: 'Track',
    signIn: 'Sign in',
    register: 'Register',
    signOut: 'Sign out',
    signInRequired: 'Sign-in required',
    cookiesDisabled: 'Cookies are disabled. Sign-in and preferences will not work.',
    sessionExpired: 'Your session has expired. Please sign in again.',
    signedOut: 'You have been signed out.',
    nav: {
      home: 'Home',
      services: 'Services',
      track: 'Track complaint',
      howItWorks: 'How it works',
      report: 'Report an issue',
      nearby: 'Nearby feed',
      myReports: 'My reports',
      map: 'Community map',
      insights: 'Insights',
      account: 'Account',
      dashboard: 'Dashboard',
      myWork: 'My work',
      allReports: 'All reports',
      officers: 'Officers',
    },
  },
};

describe('ShellComponent (IMP-097)', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ShellComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: SessionService,
          useValue: {
            authenticated: signal(false),
            user: signal(null),
            landingPath: signal('/'),
            clear: vi.fn(),
          },
        },
        {
          provide: PreferenceService,
          useValue: {
            language: signal('en'),
            effectiveTheme: signal('light'),
            textSize: signal('normal'),
            setLanguage: vi.fn(),
            setTheme: vi.fn(),
            setTextSize: vi.fn(),
          },
        },
        {
          provide: CookieProbe,
          useValue: { cookiesEnabled: () => true },
        },
        ...provideTestTransloco(translations),
      ],
    }).compileComponents();
    seedTranslations(TestBed.inject(TranslocoService), translations);
  });

  it('renders utility bar, header track and visitor navigation', () => {
    const fixture = TestBed.createComponent(ShellComponent);
    fixture.detectChanges();
    const root = fixture.nativeElement as HTMLElement;
    expect(root.querySelector('.cp-utility-bar')).toBeTruthy();
    expect(root.textContent).toContain('Emergency: 112');
    expect(root.querySelector('#cp-quick-track')).toBeTruthy();
    expect(root.textContent).toContain('Home');
    expect(root.textContent).toContain('Services');
    expect(root.textContent).toContain('Track complaint');
    expect(root.querySelector('main#main-content')).toBeTruthy();
    const sizeBtns = root.querySelectorAll('.cp-seg[aria-label="Text size"] button');
    expect(sizeBtns.length).toBe(3);
    expect(sizeBtns[0]?.getAttribute('aria-label')).toBe('Smaller text');
    expect(sizeBtns[1]?.getAttribute('aria-label')).toBe('Normal text');
    expect(sizeBtns[2]?.getAttribute('aria-label')).toBe('Larger text');
  });

  it('keeps the applied language and stays on the page when preference sync fails', async () => {
    const language = signal<'en' | 'hi'>('en');
    const setLanguage = vi.fn((lang: 'en' | 'hi') => language.set(lang));
    TestBed.resetTestingModule();
    await TestBed.configureTestingModule({
      imports: [ShellComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideRouter([{ path: 'error/:kind', children: [] }]),
        provideHttpClient(withInterceptors([problemInterceptor])),
        provideHttpClientTesting(),
        {
          provide: SessionService,
          useValue: {
            authenticated: signal(true),
            user: signal({ role: 'CITIZEN' }),
            landingPath: signal('/'),
            clear: vi.fn(),
          },
        },
        {
          provide: PreferenceService,
          useValue: {
            language,
            effectiveTheme: signal('light'),
            textSize: signal('normal'),
            setLanguage,
            setTheme: vi.fn(),
            setTextSize: vi.fn(),
          },
        },
        {
          provide: CookieProbe,
          useValue: { cookiesEnabled: () => true },
        },
        ...provideTestTransloco(translations),
      ],
    }).compileComponents();
    seedTranslations(TestBed.inject(TranslocoService), translations);

    const fixture = TestBed.createComponent(ShellComponent);
    const http = TestBed.inject(HttpTestingController);
    const router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture.detectChanges();

    fixture.componentInstance.setLanguage('hi');
    expect(setLanguage).toHaveBeenCalledWith('hi', { persistCookie: true });
    http
      .expectOne('/api/v1/preferences')
      .flush({ status: 500, code: 'INTERNAL_ERROR' }, { status: 500, statusText: 'Error' });
    await fixture.whenStable();
    fixture.detectChanges();

    expect(language()).toBe('hi');
    expect(router.navigate).not.toHaveBeenCalled();
    http.verify();
  });
});
