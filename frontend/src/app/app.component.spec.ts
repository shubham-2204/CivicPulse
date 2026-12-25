import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { TranslocoService } from '@jsverse/transloco';
import { App } from './app.component';
import { CookieProbe } from './core/preferences/cookie-probe';
import { PreferenceService } from './core/preferences/preference.service';
import { SessionService } from './core/session/session.service';
import { provideTestTransloco, seedTranslations } from '../testing/transloco-testing';

const translations = {
  app: { name: 'CivicPulse', taglineOfficial: 'Citizen grievance redressal portal' },
  role: { CITIZEN: 'Citizen', OFFICER: 'Officer', ADMINISTRATOR: 'Administrator' },
  a11y: { close: 'Close', menu: 'Menu' },
  shell: {
    skipToContent: 'Skip to content',
    utilityBar: 'Service controls',
    emergency: 'Emergency: 112',
    textSize: 'Text size',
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
    cookiesDisabled: 'Cookies disabled',
    sessionExpired: 'Session expired',
    signedOut: 'Signed out',
    nav: {
      home: 'Home',
      services: 'Services',
      track: 'Track complaint',
      howItWorks: 'How it works',
      report: 'Report an issue',
      nearby: 'Nearby',
      myReports: 'My reports',
      map: 'Map',
      insights: 'Insights',
      account: 'Account',
      dashboard: 'Dashboard',
      myWork: 'My work',
      allReports: 'All reports',
      officers: 'Officers',
    },
  },
};

describe('App', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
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
        { provide: CookieProbe, useValue: { cookiesEnabled: () => true } },
        ...provideTestTransloco(translations),
      ],
    }).compileComponents();
    seedTranslations(TestBed.inject(TranslocoService), translations);
  });

  it('should create the app', () => {
    const fixture = TestBed.createComponent(App);
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('should render the skip link and shell main landmark', () => {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('a.cp-skip-link')?.getAttribute('href')).toBe('#main-content');
    expect(compiled.querySelector('cp-shell')).toBeTruthy();
    expect(compiled.querySelector('main#main-content')).toBeTruthy();
  });
});
