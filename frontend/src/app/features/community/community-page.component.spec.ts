import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of, Subject } from 'rxjs';
import { PreferenceService } from '../../core/preferences/preference.service';
import { SessionService } from '../../core/session/session.service';
import {
  setLeafletLoaderForTests,
  setMarkerClusterLoaderForTests,
  type LeafletModule,
} from '../../shared/map/leaflet-loader';
import { provideTestTransloco } from '../../../testing/transloco-testing';
import { CommunityPageComponent } from './community-page.component';

const i18n = {
  community: {
    feedTitle: 'Nearby feed',
    mapTitle: 'Community map',
    description: 'desc',
    mapAria: 'Community map',
    empty: 'Nothing has been reported in this area.',
    widen: 'Widen the area',
    report: 'Report an issue',
    capped: 'capped',
    loadFailed: 'load fail',
    selected: '{{n}} of {{m}} selected',
    markerName: '{{title}}, {{priority}} priority, {{status}}',
    area: {
      label: 'Area',
      current: 'Current area',
      home: 'Home area',
      homeLabel: 'Home area · {{km}} km',
      requestLabel: 'Selected area · {{km}} km',
      city: 'Whole city',
      change: 'Change area',
      zone: 'Zone',
      chooseZone: 'Choose a zone',
      locality: 'Locality search',
      radius: 'Radius',
      radiusValue: '{{km}} km',
      clear: 'Clear area',
      privacy: 'privacy',
      searchUnavailable: 'unavailable',
    },
    legend: {
      label: 'Map legend',
      high: 'High · 5+ citizens',
      medium: 'Medium · 2–4 citizens',
      low: 'Low · 1 citizen',
      closed: 'Verified closed',
    },
    card: {
      reporters: 'Reporters',
      supporters: 'Supporters',
      distance: 'Distance',
      metres: '{{metres}} m',
    },
    support: {
      action: 'Support',
      supported: 'Supported',
      named: 'Support {{title}}',
      supportedNamed: 'Supported {{title}}',
    },
  },
  catalogue: { categories: { ROADS: 'Roads' } },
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
  priority: { HIGH: 'High', MEDIUM: 'Medium', LOW: 'Low' },
  tags: { yours: 'Yours' },
  progress: { explanation: 'stage' },
  map: {
    street: 'Street',
    satellite: 'Satellite',
    layer: 'Map layer',
    tilesFailed: 'fail',
    useDeviceLocation: 'Use my location',
  },
  common: { loading: 'Loading', sending: 'Sending' },
  forms: { required: 'Required' },
  errors: {
    AREA_INVALID: 'Choose a valid location and area.',
    SUPPORT_OWN: 'You are already the reporter of this issue.',
    SUPPORT_INACTIVE: 'Only active issues can receive support.',
  },
};

const card = {
  complaintId: 11,
  reference: 'CP-11',
  title: 'Pothole near market',
  category: { id: 1, code: 'ROADS', name: 'Roads' },
  address: 'Market road',
  zoneCode: 'OTHER',
  status: 'REPORTED',
  progressPercent: 0,
  reporterCount: 1,
  supporterCount: 2,
  priority: 'LOW',
  distanceMeters: 120,
  latitude: 26.91,
  longitude: 75.79,
  mine: false,
  supportedByMe: false,
};

function stubMap(): void {
  const map = {
    on: vi.fn(),
    remove: vi.fn(),
    setView: vi.fn(),
    getZoom: () => 12,
    removeLayer: vi.fn(),
  };
  const stub = {
    map: vi.fn(() => map),
    tileLayer: vi.fn(() => ({ on: vi.fn(), addTo: () => ({}) })),
    marker: vi.fn(() => ({
      setLatLng: vi.fn(),
      on: vi.fn(),
      addTo() {
        return this;
      },
      dragging: { enable: vi.fn(), disable: vi.fn() },
      getLatLng: () => ({ lat: 26.9, lng: 75.8 }),
      getElement: () => document.createElement('div'),
      remove: vi.fn(),
    })),
    divIcon: vi.fn(() => ({})),
  } as unknown as LeafletModule;
  setLeafletLoaderForTests(async () => stub);
  setMarkerClusterLoaderForTests(async () => ({
    MarkerClusterGroup: class {
      addLayer() {
        return this;
      }
      clearLayers() {
        return this;
      }
      addTo() {
        return this;
      }
    } as unknown as new (...args: unknown[]) => never,
  }));
}

describe('CommunityPageComponent (IMP-157)', () => {
  beforeEach(() => {
    sessionStorage.clear();
    stubMap();
    TestBed.configureTestingModule({
      imports: [CommunityPageComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        provideTestTransloco(i18n),
        {
          provide: ActivatedRoute,
          useValue: {
            queryParamMap: of(convertToParamMap({})),
            snapshot: { queryParamMap: convertToParamMap({}), routeConfig: { path: '' } },
          },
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

  afterEach(() => {
    setLeafletLoaderForTests(null);
    setMarkerClusterLoaderForTests(null);
  });

  it('loads the nearby feed and shows a support control without reporter identity', async () => {
    const fixture = TestBed.createComponent(CommunityPageComponent);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/v1/profile').flush({
      displayName: 'Citizen',
      email: 'c@example.com',
      role: 'CITIZEN',
      memberSince: '2026-01-01T00:00:00Z',
      dateOfBirth: null,
      phone: null,
      address: null,
      city: null,
      postalCode: null,
      neighbourhood: null,
      homeLatitude: 26.9,
      homeLongitude: 75.8,
      language: 'en',
      theme: 'system',
    });
    http.expectOne('/api/v1/zones').flush({
      zones: [
        {
          code: 'Z1',
          nameEn: 'Fixture Zone',
          nameHi: 'Fixture Zone',
          centre: { lat: 26.91, lon: 75.79 },
          localityCount: 1,
        },
      ],
      other: { code: 'OTHER', nameEn: 'Other', nameHi: 'Other' },
    });
    const feed = http.expectOne((req) => req.url.includes('/api/v1/community/feed'));
    feed.flush({
      area: { lat: 26.9, lon: 75.8, radiusKm: 5, source: 'HOME' },
      items: [card],
    });
    await fixture.whenStable();
    fixture.detectChanges();
    const root = fixture.nativeElement as HTMLElement;
    expect(root.textContent).toContain('Nearby feed');
    expect(root.textContent).toContain('Pothole near market');
    expect(root.textContent).toContain('CP-11');
    expect(root.textContent).toContain('Support');
    expect(root.textContent).not.toContain('Citizen Name');
    expect(root.textContent).toContain('Home area');
    http.verify();
  });

  it('shows the invalid area message without calling the community API', async () => {
    TestBed.resetTestingModule();
    stubMap();
    TestBed.configureTestingModule({
      imports: [CommunityPageComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        provideTestTransloco(i18n),
        {
          provide: ActivatedRoute,
          useValue: {
            queryParamMap: of(convertToParamMap({ lat: '26.9' })),
            snapshot: {
              queryParamMap: convertToParamMap({ lat: '26.9' }),
              routeConfig: { path: '' },
            },
          },
        },
        {
          provide: SessionService,
          useValue: {
            user: signal({ role: 'CITIZEN' }),
            maps: signal(null),
            city: signal({ name: 'Jaipur', centre: { lat: 26.9, lon: 75.8 }, defaultRadiusKm: 5 }),
          },
        },
        {
          provide: PreferenceService,
          useValue: { language: signal('en'), theme: signal('system') },
        },
      ],
    });
    const fixture = TestBed.createComponent(CommunityPageComponent);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/v1/profile').flush({
      displayName: 'Citizen',
      email: 'c@example.com',
      role: 'CITIZEN',
      memberSince: '2026-01-01T00:00:00Z',
      homeLatitude: null,
      homeLongitude: null,
      language: 'en',
      theme: 'system',
    });
    http
      .expectOne('/api/v1/zones')
      .flush({ zones: [], other: { code: 'OTHER', nameEn: 'Other', nameHi: 'Other' } });
    await fixture.whenStable();
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'Choose a valid location and area.',
    );
    http.expectNone((req) => req.url.includes('/api/v1/community/'));
    http.verify();
  });

  it('keeps the newest community list when an earlier response arrives last', async () => {
    const queryParamMap = new Subject<ReturnType<typeof convertToParamMap>>();
    TestBed.resetTestingModule();
    stubMap();
    TestBed.configureTestingModule({
      imports: [CommunityPageComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        provideTestTransloco(i18n),
        {
          provide: ActivatedRoute,
          useValue: {
            queryParamMap,
            snapshot: { queryParamMap: convertToParamMap({}), routeConfig: { path: '' } },
          },
        },
        {
          provide: SessionService,
          useValue: {
            user: signal({ role: 'CITIZEN' }),
            maps: signal(null),
            city: signal({ name: 'Jaipur', centre: { lat: 26.9, lon: 75.8 }, defaultRadiusKm: 5 }),
          },
        },
        {
          provide: PreferenceService,
          useValue: { language: signal('en'), theme: signal('system') },
        },
      ],
    });

    const fixture = TestBed.createComponent(CommunityPageComponent);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/v1/profile').flush({
      displayName: 'Citizen',
      email: 'c@example.com',
      role: 'CITIZEN',
      memberSince: '2026-01-01T00:00:00Z',
      homeLatitude: null,
      homeLongitude: null,
      language: 'en',
      theme: 'system',
    });
    http
      .expectOne('/api/v1/zones')
      .flush({ zones: [], other: { code: 'OTHER', nameEn: 'Other', nameHi: 'Other' } });
    queryParamMap.next(convertToParamMap({ radiusKm: '5' }));
    const first = http.expectOne((req) => req.url.includes('/api/v1/community/feed'));
    queryParamMap.next(convertToParamMap({ radiusKm: '8' }));
    expect(first.cancelled).toBe(true);
    http
      .expectOne((req) => req.url.includes('/api/v1/community/feed'))
      .flush({
        area: { lat: 26.9, lon: 75.8, radiusKm: 8, source: 'REQUEST' },
        items: [{ ...card, title: 'Newest nearby pothole' }],
      });
    await fixture.whenStable();
    fixture.detectChanges();
    expect(fixture.componentInstance.items()[0]?.title).toBe('Newest nearby pothole');
    http.verify();
  });
});
