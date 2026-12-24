import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { PreferenceService } from '../../core/preferences/preference.service';
import { provideTestTransloco } from '../../../testing/transloco-testing';
import { TrackPageComponent } from './track-page.component';

const i18n = {
  track: {
    title: 'Track a complaint',
    referenceLabel: 'Reference number',
    action: 'Track',
    checkNumber: 'Check the number and try again.',
    helpFindTitle: 'Where to find a reference',
    helpFindBody: 'find body',
    helpShownTitle: 'What is shown here',
    helpShownBody: 'shown body',
    helpSignInTitle: 'Sign in for full details',
    helpSignInBody: 'sign in body',
    zone: 'Zone',
    submitted: 'Submitted',
    location: 'Location',
    due: 'Target resolution date',
    lastUpdate: 'Last update',
    timeline: 'Public timeline',
    privacyNote: 'Names, contacts and officer notes are private.',
    loadFailed: 'fail',
  },
  errors: { TRACKING_NOT_FOUND: 'No complaint found with this reference number.' },
  status: {
    OVERDUE: 'Overdue',
    chip: {
      REPORTED: 'Awaiting review',
      ASSIGNED: 'Assigned',
      IN_PROGRESS: 'In progress',
      RESOLVED: 'Ready to verify',
      CLOSED: 'Verified closed',
      REJECTED: 'Rejected',
    },
  },
  stepper: {
    label: 'Progress stages',
    stage: {
      submitted: 'Submitted',
      assigned: 'Assigned',
      inProgress: 'Work in progress',
      repairDone: 'Repair done',
      verifiedClosed: 'Verified closed',
      rejected: 'Rejected',
    },
    state: {
      completed: 'completed',
      current: 'current',
      notReached: 'not reached',
      rejected: 'rejected',
    },
  },
  timeline: { REPORTED: 'Reported', REJECTED: 'Rejected' },
  common: { loading: 'Loading', sending: 'Sending', notAvailable: 'n/a' },
};

const tracking = {
  reference: 'CP-2026-ABCDEF123456',
  title: 'Pothole near market',
  category: { name: 'Roads' },
  department: { name: 'Roads' },
  status: 'REPORTED',
  zoneCode: 'OTHER',
  address: 'Market road',
  createdAt: '2026-01-01T00:00:00Z',
  dueAt: '2026-01-08T00:00:00Z',
  overdue: false,
  updatedAt: '2026-01-01T00:00:00Z',
  timeline: [{ eventCode: 'REPORTED', status: 'REPORTED', at: '2026-01-01T00:00:00Z' }],
};

function configure(reference: string | null): void {
  TestBed.configureTestingModule({
    imports: [TrackPageComponent],
    providers: [
      provideZonelessChangeDetection(),
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter([]),
      provideTestTransloco(i18n),
      {
        provide: PreferenceService,
        useValue: {
          language: signal('en'),
          theme: signal('system'),
        },
      },
      {
        provide: ActivatedRoute,
        useValue: {
          paramMap: of(convertToParamMap(reference ? { reference } : {})),
          snapshot: { paramMap: convertToParamMap(reference ? { reference } : {}) },
        },
      },
    ],
  });
}

describe('TrackPageComponent (IMP-160)', () => {
  it('shows help cards before a search', async () => {
    configure(null);
    const fixture = TestBed.createComponent(TrackPageComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    const root = fixture.nativeElement as HTMLElement;
    expect(root.textContent).toContain('Where to find a reference');
    expect(root.textContent).toContain('What is shown here');
    expect(root.textContent).toContain('Sign in for full details');
    expect(root.querySelector('.cp-track-page__result')).toBeNull();
  });

  it('shows public progress without identity fields', async () => {
    configure('CP-2026-ABCDEF123456');
    const fixture = TestBed.createComponent(TrackPageComponent);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/v1/zones').flush({
      zones: [],
      other: { code: 'OTHER', nameEn: 'Other areas', nameHi: 'Other areas' },
    });
    http.expectOne('/api/v1/catalogue').flush({ departments: [], categories: [] });
    http.expectOne('/api/v1/public/tracking/CP-2026-ABCDEF123456').flush(tracking);
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.componentInstance.loading()).toBe(false);
    });
    const root = fixture.nativeElement as HTMLElement;
    expect(root.textContent).toContain('CP-2026-ABCDEF123456');
    expect(root.textContent).toContain('Pothole near market');
    expect(root.textContent).toContain('Market road');
    expect(root.textContent).toContain('Names, contacts and officer notes are private.');
    expect(root.textContent).not.toContain('reporter');
    expect(root.querySelector('a[href*="/complaints/"]')).toBeNull();
    http.verify();
  });

  it('shows the uniform not-found message', async () => {
    configure('NO-SUCH');
    const fixture = TestBed.createComponent(TrackPageComponent);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/v1/zones').flush({
      zones: [],
      other: { code: 'OTHER', nameEn: 'Other areas', nameHi: 'Other areas' },
    });
    http.expectOne('/api/v1/catalogue').flush({ departments: [], categories: [] });
    http
      .expectOne('/api/v1/public/tracking/NO-SUCH')
      .flush({ status: 404, code: 'TRACKING_NOT_FOUND' }, { status: 404, statusText: 'Not Found' });
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.componentInstance.loading()).toBe(false);
    });
    const root = fixture.nativeElement as HTMLElement;
    expect(root.textContent).toContain('No complaint found with this reference number.');
    expect(root.textContent).toContain('Check the number and try again.');
    expect(root.textContent).not.toContain('Where to find a reference');
    http.verify();
  });
});
