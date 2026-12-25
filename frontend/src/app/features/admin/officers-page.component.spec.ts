import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTestTransloco } from '../../../testing/transloco-testing';
import { OfficersPageComponent } from './officers-page.component';

const i18n = {
  officers: {
    title: 'Officers',
    description: 'desc',
    empty: 'None',
    createTitle: 'Create officer',
    create: 'Create officer',
    enable: 'Enable',
    disable: 'Disable',
    enableNamed: 'Enable {{name}}',
    disableNamed: 'Disable {{name}}',
    enableTitle: 'Enable?',
    disableTitle: 'Disable?',
    enableBody: 'Enable body',
    disableBody: 'Disable body',
    created: 'Officer created',
    updated: 'Officer updated',
    department: 'Department',
    loadFailed: 'load fail',
    actionFailed: 'action fail',
    errors: { displayName: 'name', department: 'dept' },
  },
  auth: {
    fields: { displayName: 'Name', email: 'Email', password: 'Password' },
    hints: { password: 'hint' },
    errors: { email: 'email', passwordRule: 'password' },
  },
  tags: { enabled: 'Enabled', disabled: 'Disabled' },
  forms: { required: '*', choose: 'Choose', showPassword: 'show', hidePassword: 'hide' },
  dialogs: { cancel: 'Cancel' },
  common: { loading: 'Loading', sending: 'Sending' },
  errors: {
    OFFICER_HAS_ACTIVE_WORK: 'active work',
    OFFICER_UNKNOWN: 'unknown',
    DEPARTMENT_INVALID: 'dept',
    EMAIL_ALREADY_REGISTERED: 'taken',
    PASSWORD_RULE: 'rule',
  },
  catalogue: { departments: { ROADS: 'Roads' } },
};

describe('OfficersPageComponent (IMP-136)', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [OfficersPageComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        provideTestTransloco(i18n),
      ],
    });
  });

  it('lists officers including disabled', async () => {
    const fixture = TestBed.createComponent(OfficersPageComponent);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http
      .expectOne((r) => r.url.includes('/api/v1/admin/officers'))
      .flush({
        items: [
          {
            id: 9,
            displayName: 'Officer Nine',
            email: 'nine@example.com',
            department: { id: 1, name: 'Roads' },
            enabled: false,
            createdAt: '2026-01-01T00:00:00Z',
          },
        ],
      });
    http.expectOne('/api/v1/catalogue').flush({
      departments: [{ id: 1, code: 'ROADS', name: 'Roads', enabled: true }],
      categories: [],
    });
    await fixture.whenStable();
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    const root = fixture.nativeElement as HTMLElement;
    expect(root.textContent).toContain('Officer Nine');
    expect(root.textContent).toContain('Disabled');
    http.verify();
  });

  it('keeps the enable dialog open until the officer toggle finishes', async () => {
    const fixture = TestBed.createComponent(OfficersPageComponent);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http
      .expectOne((r) => r.url.includes('/api/v1/admin/officers'))
      .flush({
        items: [
          {
            id: 9,
            displayName: 'Officer Nine',
            email: 'nine@example.com',
            department: { id: 1, name: 'Roads' },
            enabled: false,
            createdAt: '2026-01-01T00:00:00Z',
          },
        ],
      });
    http.expectOne('/api/v1/catalogue').flush({
      departments: [{ id: 1, code: 'ROADS', name: 'Roads', enabled: true }],
      categories: [],
    });
    await fixture.whenStable();
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    fixture.componentInstance.askEnable({
      id: 9,
      displayName: 'Officer Nine',
      email: 'nine@example.com',
      department: { id: 1, name: 'Roads' },
      enabled: false,
      createdAt: '2026-01-01T00:00:00Z',
    });
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Enable?');

    const confirm = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('.cp-dialog button'),
    ).find((el) => el.textContent?.includes('Enable')) as HTMLButtonElement;
    confirm.click();
    fixture.detectChanges();
    expect(fixture.componentInstance.pending()).not.toBeNull();
    expect((fixture.nativeElement as HTMLElement).querySelector('.cp-dialog')).toBeTruthy();

    http.expectOne('/api/v1/admin/officers/9/enable').flush({
      id: 9,
      displayName: 'Officer Nine',
      email: 'nine@example.com',
      department: { id: 1, name: 'Roads' },
      enabled: true,
      createdAt: '2026-01-01T00:00:00Z',
    });
    await fixture.whenStable();
    fixture.detectChanges();
    expect(fixture.componentInstance.pending()).toBeNull();
    expect((fixture.nativeElement as HTMLElement).querySelector('.cp-dialog')).toBeNull();
    http.verify();
  });
});
