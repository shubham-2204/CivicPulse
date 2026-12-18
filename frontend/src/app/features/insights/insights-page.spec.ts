import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { PreferenceService } from '../../core/preference.service';
import { provideTestTransloco } from '../../testing/transloco-testing';
import { InsightsPageComponent } from './insights-page.component';

const i18n = {
  insights: {
    title: 'Insights',
    scopeOwn: 'Your own reports',
    scopeAssigned: 'Your assigned reports',
    scopeAll: 'All community reports',
    exportCsv: 'Export CSV',
    tileAverage: 'Average time to verified closure',
    hoursUnit: 'hours',
    tileOverdue: 'Open complaints past target time',
    tileZones: 'Zones with complaints',
    byServiceTitle: 'Complaints by service',
    byZoneTitle: 'Complaints by zone',
    workloadTitle: 'Department workload',
    workloadDesc: 'counts',
    loadFailed: 'fail',
    exportFailed: 'export fail',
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
  catalogue: {
    departments: { ROADS: 'Roads' },
    categories: { ROADS: 'Roads' },
  },
  common: { loading: 'Loading', noData: 'No data', sending: 'Sending' },
};

const citizenInsights = {
  scope: 'OWN',
  statusCounts: {
    REPORTED: 2,
    ASSIGNED: 1,
    IN_PROGRESS: 0,
    RESOLVED: 0,
    CLOSED: 0,
    REJECTED: 1,
  },
  overdueCount: 1,
  zonesWithComplaints: 1,
  averageHoursToClosure: null,
  byCategory: [{ category: { id: 1, code: 'ROADS', name: 'Roads' }, count: 4 }],
  byZone: [{ zoneCode: 'OTHER', count: 4 }],
};

const adminInsights = {
  ...citizenInsights,
  scope: 'ALL',
  averageHoursToClosure: 12.5,
  departmentWorkload: [
    { department: { id: 1, code: 'ROADS', name: 'Roads' }, open: 3, overdue: 1, closed: 2 },
  ],
};

describe('InsightsPageComponent (IMP-159)', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [InsightsPageComponent],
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

  it('renders citizen scope, static tiles, average dash and no workload', async () => {
    const fixture = TestBed.createComponent(InsightsPageComponent);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/v1/insights').flush(citizenInsights);
    http.expectOne('/api/v1/zones').flush({
      zones: [],
      other: { code: 'OTHER', nameEn: 'Other areas', nameHi: 'Other areas' },
    });
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.componentInstance.loading()).toBe(false);
    });
    const root = fixture.nativeElement as HTMLElement;
    expect(root.textContent).toContain('Your own reports');
    expect(root.textContent).toContain('Awaiting review');
    expect(root.textContent).toContain('-');
    expect(root.textContent).toContain('Complaints by service');
    expect(root.textContent).not.toContain('Department workload');
    expect(root.querySelectorAll('a.cp-kpi')).toHaveLength(0);
    expect(root.querySelectorAll('div.cp-kpi')).toHaveLength(9);
    http.verify();
  });

  it('shows administrator workload and one-decimal average', async () => {
    const fixture = TestBed.createComponent(InsightsPageComponent);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/v1/insights').flush(adminInsights);
    http.expectOne('/api/v1/zones').flush({
      zones: [],
      other: { code: 'OTHER', nameEn: 'Other areas', nameHi: 'Other areas' },
    });
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.componentInstance.loading()).toBe(false);
    });
    const root = fixture.nativeElement as HTMLElement;
    expect(root.textContent).toContain('All community reports');
    expect(root.textContent).toContain('12.5');
    expect(root.textContent).toContain('Department workload');
    http.verify();
  });
});
