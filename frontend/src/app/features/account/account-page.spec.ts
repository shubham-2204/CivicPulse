import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { PreferenceService } from '../../core/preferences/preference.service';
import { SessionService } from '../../core/session/session.service';
import { provideTestTransloco } from '../../../testing/transloco-testing';
import { AccountPageComponent } from './account-page.component';

const profile = {
  displayName: 'Ada',
  email: 'ada@example.com',
  role: 'CITIZEN',
  memberSince: '2026-01-01T00:00:00Z',
  dateOfBirth: null,
  phone: null,
  address: null,
  city: null,
  postalCode: null,
  neighbourhood: null,
  homeLatitude: null,
  homeLongitude: null,
  language: 'en',
  theme: 'system',
};

const i18n = {
  account: {
    title: 'Account',
    description: 'desc',
    identity: 'Identity',
    preferences: 'Preferences',
    personal: 'Personal',
    homeLocation: 'Home',
    save: 'Save',
    saved: 'Saved',
    memberSince: 'Since {{date}}',
    textSizeNote: 'note',
    geocodeNotice: 'geo',
    fields: {
      displayName: 'Name',
      email: 'Email',
      language: 'Language',
      theme: 'Theme',
      dateOfBirth: 'DOB',
      phone: 'Phone',
      address: 'Address',
      city: 'City',
      postalCode: 'Postal',
      neighbourhood: 'Neighbourhood',
    },
    theme: { system: 'System', light: 'Light', dark: 'Dark' },
    errors: { generic: 'err', load: 'load' },
  },
  shell: { langEn: 'English', langHi: 'Hindi' },
  role: { CITIZEN: 'Citizen' },
  common: { loading: 'Loading', sending: 'Sending' },
  forms: { required: '(required)', switchOn: 'On', switchOff: 'Off', choose: 'Choose' },
  map: {
    pickerAria: 'Map',
    latitude: 'Lat',
    longitude: 'Lon',
    applyCoordinates: 'Apply',
    useDeviceLocation: 'Locate',
    pinRequired: 'Pin',
    invalidCoordinates: 'Bad',
    locationDenied: 'Denied',
    locationUnavailable: 'Unavailable',
    search: 'Search',
    searchUnavailable: 'Search unavailable',
    near: 'Near {{locality}}',
  },
};

describe('AccountPageComponent (IMP-121)', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        provideTestTransloco(i18n),
        {
          provide: SessionService,
          useValue: {
            limits: signal(null),
            maps: signal(null),
            city: signal({ name: 'Jaipur', centre: { lat: 26.9, lon: 75.8 }, defaultRadiusKm: 2 }),
            refresh: async () => ({}),
          },
        },
        {
          provide: PreferenceService,
          useValue: {
            language: signal('en'),
            theme: signal('system'),
            setLanguage: vi.fn(),
            setTheme: vi.fn(),
          },
        },
      ],
    });
  });

  it('loads profile and saves language/theme only after Save (DO-04)', async () => {
    const fixture = TestBed.createComponent(AccountPageComponent);
    const http = TestBed.inject(HttpTestingController);
    const preferences = TestBed.inject(PreferenceService);

    fixture.detectChanges();
    http.expectOne('/api/v1/profile').flush(profile);
    await fixture.whenStable();
    fixture.detectChanges();
    http.expectOne('/api/v1/zones').flush({
      zones: [],
      other: { code: 'OTHER', nameEn: 'Other areas', nameHi: 'Other areas' },
    });
    await fixture.whenStable();
    fixture.detectChanges();

    expect(preferences.setLanguage).not.toHaveBeenCalled();

    fixture.componentInstance.form.patchValue({
      language: 'hi',
      theme: 'dark',
      displayName: 'Ada',
    });
    const pending = fixture.componentInstance.save();
    const put = http.expectOne('/api/v1/profile');
    expect(put.request.body.language).toBe('hi');
    expect(put.request.body.theme).toBe('dark');
    put.flush({ ...profile, language: 'hi', theme: 'dark' });
    await pending;

    expect(preferences.setLanguage).toHaveBeenCalledWith('hi', { persistCookie: false });
    expect(preferences.setTheme).toHaveBeenCalledWith('dark', { persistCookie: false });
    http.verify();
  });
});
