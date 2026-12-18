import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { PreferenceService } from '../../core/preference.service';
import { provideTestTransloco } from '../../testing/transloco-testing';
import { HomePageComponent } from './home-page.component';

const i18n = {
  home: {
    title: 'CivicPulse',
    intro: 'intro',
    report: 'Report an issue',
    track: 'Track a complaint',
    trackLabel: 'Reference number',
    trackAction: 'Track',
    figuresTitle: 'City-wide figures',
    tileTotal: 'Total complaints',
    tileAwaiting: 'Awaiting review',
    tileWorking: 'Being worked on',
    tileResolved: 'Resolved',
    tileResolvedPercent: 'Resolved percentage',
    tileAverage: 'Average hours to verified closure',
    tileCategories: 'Service categories',
    tileZones: 'Zones',
    hoursUnit: 'hours',
    averageNoData: 'No data',
    catalogueTitle: 'Services',
    howTitle: 'How it works',
    howReport: 'Report',
    howReportBody: 'report body',
    howAssign: 'Assign',
    howAssignBody: 'assign body',
    howRepair: 'Repair',
    howRepairBody: 'repair body',
    howVerify: 'Verify',
    howVerifyBody: 'verify body',
    anonTitle: 'Anonymity',
    anonBody: 'anon body',
    zonesTitle: 'Zones',
    statsFailed: 'stats fail',
    catalogueFailed: 'cat fail',
    zonesFailed: 'zone fail',
  },
  catalogue: {
    departments: { ROADS: 'Roads' },
    categories: { ROADS: 'Roads' },
  },
  report: { targetHours: '{{hours}} hours' },
  common: { loading: 'Loading' },
};

const stats = {
  total: 0,
  awaitingReview: 0,
  beingWorkedOn: 0,
  resolved: 0,
  resolvedPercent: 0,
  averageHoursToClosure: null,
  categoryCount: 16,
  zoneCount: 1,
};

describe('HomePageComponent (IMP-161)', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [HomePageComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        provideTestTransloco(i18n),
        {
          provide: PreferenceService,
          useValue: { language: signal('en'), theme: signal('system') },
        },
      ],
    });
  });

  it('renders figures, catalogue links, how it works, anonymity and zones', async () => {
    const fixture = TestBed.createComponent(HomePageComponent);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/v1/public/statistics').flush(stats);
    http.expectOne('/api/v1/catalogue').flush({
      departments: [{ id: 1, code: 'ROADS', name: 'Roads', enabled: true }],
      categories: [
        {
          id: 1,
          code: 'ROADS',
          name: 'Roads',
          departmentId: 1,
          targetHours: 168,
          iconCode: 'road',
        },
      ],
    });
    http.expectOne('/api/v1/zones').flush({
      zones: [],
      other: { code: 'OTHER', nameEn: 'Other areas', nameHi: 'अन्य क्षेत्र' },
    });
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.componentInstance.statsLoading()).toBe(false);
    });
    const root = fixture.nativeElement as HTMLElement;
    expect(root.querySelector('#services')).toBeTruthy();
    expect(root.querySelector('#how-it-works')).toBeTruthy();
    expect(root.textContent).toContain('—');
    expect(root.textContent).toContain('How it works');
    expect(root.textContent).toContain('Anonymity');
    expect(root.textContent).toContain('Other areas');
    const report = [...root.querySelectorAll('a')].find((el) =>
      el.textContent?.includes('Report an issue'),
    );
    expect(report?.getAttribute('href')).toBe('/report');
    const category = root.querySelector('a.cp-home__category') as HTMLAnchorElement;
    expect(category.getAttribute('href')).toContain('/report');
    expect(category.getAttribute('href')).toContain('category=ROADS');
    http.verify();
  });
});
