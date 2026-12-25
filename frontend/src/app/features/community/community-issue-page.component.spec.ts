import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { PreferenceService } from '../../core/preferences/preference.service';
import { SessionService } from '../../core/session/session.service';
import { setLeafletLoaderForTests, type LeafletModule } from '../../shared/map/leaflet-loader';
import { provideTestTransloco } from '../../../testing/transloco-testing';
import { CommunityIssuePageComponent } from './community-issue-page.component';

const i18n = {
  community: {
    issue: {
      back: 'Back to community',
      timeline: 'Public timeline',
      priorityHelp: 'How priority works',
      priorityBody: 'priority body',
      category: 'Category',
      zone: 'Zone',
      location: 'Location',
      citizens: 'Citizens reporting',
      supporters: 'Supporters',
      reported: 'Reported',
      openFull: 'Open full report',
      mapAria: 'Issue location map',
    },
    support: {
      action: 'Support',
      supported: 'Supported',
      named: 'Support {{title}}',
      supportedNamed: 'Supported {{title}}',
    },
    supportFailed: 'fail',
  },
  status: {
    chip: {
      REPORTED: 'Awaiting review',
      ASSIGNED: 'Assigned',
      IN_PROGRESS: 'In progress',
      RESOLVED: 'Ready to verify',
      CLOSED: 'Verified closed',
      REJECTED: 'Rejected',
    },
  },
  catalogue: { categories: { ROADS: 'Roads' } },
  priority: { HIGH: 'High', MEDIUM: 'Medium', LOW: 'Low' },
  progress: { explanation: 'Shows the stage reached, not time remaining.' },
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
  timeline: { REPORTED: 'Reported' },
  map: { street: 'Street', satellite: 'Satellite', layer: 'Map layer', tilesFailed: 'fail' },
  common: { loading: 'Loading', sending: 'Sending', notAvailable: 'n/a' },
  errors: {
    SUPPORT_OWN: 'You are already the reporter of this issue.',
    SUPPORT_INACTIVE: 'Only active issues can receive support.',
  },
};

const summary = {
  complaintId: 11,
  reference: 'CP-11',
  title: 'Pothole near market',
  category: { id: 1, code: 'ROADS', name: 'Roads' },
  address: 'Market road',
  zoneCode: 'OTHER',
  status: 'IN_PROGRESS',
  progressPercent: 50,
  reporterCount: 2,
  supporterCount: 3,
  priority: 'MEDIUM',
  distanceMeters: null,
  latitude: 26.91,
  longitude: 75.79,
  mine: false,
  supportedByMe: false,
  createdAt: '2026-01-01T00:00:00Z',
  publicTimeline: [{ eventCode: 'REPORTED', status: 'REPORTED', at: '2026-01-01T00:00:00Z' }],
  canOpenFullReport: false,
  canSupport: true,
};

function stubMap(): void {
  const map = {
    on: vi.fn(),
    remove: vi.fn(),
    setView: vi.fn(),
    getZoom: () => 13,
    removeLayer: vi.fn(),
  };
  const marker = {
    setLatLng: vi.fn(),
    on: vi.fn(),
    addTo() {
      return this;
    },
    dragging: { enable: vi.fn(), disable: vi.fn() },
    getLatLng: () => ({ lat: 26.9, lng: 75.8 }),
    getElement: () => document.createElement('div'),
    remove: vi.fn(),
  };
  setLeafletLoaderForTests(
    async () =>
      ({
        map: vi.fn(() => map),
        tileLayer: vi.fn(() => ({ on: vi.fn(), addTo: () => ({}) })),
        marker: vi.fn(() => marker),
        divIcon: vi.fn(() => ({})),
      }) as unknown as LeafletModule,
  );
}

describe('CommunityIssuePageComponent (IMP-158)', () => {
  beforeEach(() => {
    stubMap();
    TestBed.configureTestingModule({
      imports: [CommunityIssuePageComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        provideTestTransloco(i18n),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ id: '11' }) } },
        },
        {
          provide: SessionService,
          useValue: {
            user: signal({ role: 'CITIZEN' }),
            maps: signal({
              street: {
                urlTemplate: 'https://tiles.example/{z}/{x}/{y}.png',
                attribution: 't',
                maxZoom: 19,
              },
              satellite: {
                urlTemplate: 'https://sat.example/{z}/{x}/{y}.png',
                attribution: 's',
                maxZoom: 18,
              },
            }),
            city: signal({ name: 'Jaipur', centre: { lat: 26.9, lon: 75.8 }, defaultRadiusKm: 5 }),
          },
        },
        {
          provide: PreferenceService,
          useValue: { language: signal('en'), theme: signal('system') },
        },
      ],
    });
  });

  afterEach(() => setLeafletLoaderForTests(null));

  it('renders the public summary and support without reporter identity', async () => {
    const fixture = TestBed.createComponent(CommunityIssuePageComponent);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/v1/community/issues/11').flush(summary);
    http.expectOne('/api/v1/zones').flush({
      zones: [],
      other: { code: 'OTHER', nameEn: 'Other areas', nameHi: 'Other areas' },
    });
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.componentInstance.loading()).toBe(false);
    });
    const root = fixture.nativeElement as HTMLElement;
    expect(root.textContent).toContain('Pothole near market');
    expect(root.textContent).toContain('CP-11');
    expect(root.textContent).toContain('How priority works');
    expect(root.textContent).toContain('Support');
    expect(root.textContent).not.toContain('Open full report');
    expect(root.textContent).not.toContain('Citizen Name');
    http.verify();
  });

  it('records support and then shows the supported state', async () => {
    const fixture = TestBed.createComponent(CommunityIssuePageComponent);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/v1/community/issues/11').flush(summary);
    http.expectOne('/api/v1/zones').flush({
      zones: [],
      other: { code: 'OTHER', nameEn: 'Other areas', nameHi: 'Other areas' },
    });
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.componentInstance.loading()).toBe(false);
    });
    const button = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('button'),
    ).find((el) => el.textContent?.includes('Support'));
    button?.click();
    fixture.detectChanges();
    http
      .expectOne('/api/v1/community/issues/11/support')
      .flush({ supported: true, supporterCount: 4 });
    await fixture.whenStable();
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Supported');
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('4');
    http.verify();
  });

  it('sends a missing issue to the not-found page', async () => {
    const fixture = TestBed.createComponent(CommunityIssuePageComponent);
    const http = TestBed.inject(HttpTestingController);
    const router = TestBed.inject(Router);
    const nav = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture.detectChanges();
    http
      .expectOne('/api/v1/community/issues/11')
      .flush({ code: 'REPORT_NOT_FOUND', status: 404 }, { status: 404, statusText: 'Not Found' });
    http.expectOne('/api/v1/zones').flush({
      zones: [],
      other: { code: 'OTHER', nameEn: 'Other areas', nameHi: 'Other areas' },
    });
    await vi.waitFor(() => {
      expect(nav).toHaveBeenCalledWith(['/error', 'report-missing']);
    });
  });
});
