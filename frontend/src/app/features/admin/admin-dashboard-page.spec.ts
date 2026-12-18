import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { PreferenceService } from '../../core/preference.service';
import { provideTestTransloco } from '../../testing/transloco-testing';
import { AdminDashboardPageComponent } from './admin-dashboard-page.component';

const i18n = {
  adminDashboard: {
    title: 'Administrator dashboard',
    description: 'desc',
    tileAll: 'All complaints',
    tileAwaiting: 'Awaiting review',
    tileAssigned: 'Assigned or in progress',
    tileOverdue: 'Past target time',
    tileClosed: 'Verified closed',
    tileAverage: 'Average time to verified fix',
    tileOfficers: 'Active officers',
    hoursUnit: 'hours',
    awaitingTitle: 'Awaiting your review',
    overdueTitle: 'Past target resolution time',
    viewAll: 'View all',
    overdueOf: '{{shown}} of {{total}}',
    emptyAwaiting: 'None awaiting',
    emptyOverdue: 'None overdue',
    workloadTitle: 'Department workload',
    workloadDesc: 'counts',
    byZoneTitle: 'Complaints by zone',
    topServicesTitle: 'Top services',
    insightsLink: 'Insights',
    loadFailed: 'fail',
  },
  catalogue: {
    departments: { ROADS: 'Roads' },
    categories: { ROADS: 'Roads' },
  },
  common: { loading: 'Loading', noData: 'No data' },
  status: { OVERDUE: 'Overdue' },
};

const dashboard = {
  tiles: {
    all: 12,
    awaitingReview: 3,
    assignedOrInProgress: 4,
    overdue: 2,
    verifiedClosed: 3,
    averageHoursToClosure: 10.5,
    activeOfficers: 6,
  },
  awaitingReview: [
    {
      id: 9,
      reference: 'CP-DASH-1',
      title: 'Needs review',
      address: 'Street',
      status: 'REPORTED',
      overdue: false,
      dueAt: '2026-01-02T00:00:00Z',
      createdAt: '2026-01-01T00:00:00Z',
      updatedAt: '2026-01-01T00:00:00Z',
      category: { id: 1, code: 'ROADS', name: 'Roads' },
      department: { id: 1, code: 'ROADS', name: 'Roads' },
      zoneCode: 'ZONE_A',
      anonymous: false,
      assignedOfficerName: null,
    },
  ],
  departmentWorkload: [
    { department: { id: 1, code: 'ROADS', name: 'Roads' }, open: 4, overdue: 1, closed: 2 },
  ],
  overdue: [
    {
      id: 11,
      reference: 'CP-DASH-2',
      title: 'Past due pothole',
      address: 'Street',
      status: 'REPORTED',
      overdue: true,
      dueAt: '2026-01-01T00:00:00Z',
      createdAt: '2025-12-01T00:00:00Z',
      updatedAt: '2025-12-01T00:00:00Z',
      category: { id: 1, code: 'ROADS', name: 'Roads' },
      department: { id: 1, code: 'ROADS', name: 'Roads' },
      zoneCode: 'ZONE_A',
      anonymous: false,
      assignedOfficerName: null,
    },
  ],
  overdueTotal: 2,
  byZone: [{ zoneCode: 'ZONE_A', count: 12 }],
  topServices: [{ category: { id: 1, code: 'ROADS', name: 'Roads' }, count: 12 }],
};

describe('AdminDashboardPageComponent (IMP-137)', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [AdminDashboardPageComponent],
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

  it('renders API-39 figures and AF-02 tile links', async () => {
    const fixture = TestBed.createComponent(AdminDashboardPageComponent);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/v1/admin/dashboard').flush(dashboard);
    await fixture.whenStable();
    fixture.detectChanges();
    const root = fixture.nativeElement as HTMLElement;
    expect(root.textContent).toContain('12');
    expect(root.textContent).toContain('10.5');
    expect(root.textContent).toContain('Needs review');
    expect(root.textContent).toContain('1 of 2');
    expect(root.textContent).toContain('Past due pothole');
    expect(root.textContent).toContain('Overdue');
    const linked = [...root.querySelectorAll('a.cp-kpi')];
    expect(linked).toHaveLength(3);
    expect(linked.some((el) => el.textContent?.includes('All complaints'))).toBe(true);
    expect(linked.some((el) => el.textContent?.includes('Awaiting review'))).toBe(true);
    expect(linked.some((el) => el.textContent?.includes('Verified closed'))).toBe(true);
    const staticAssigned = [...root.querySelectorAll('div.cp-kpi')].find((el) =>
      el.textContent?.includes('Assigned or in progress'),
    );
    expect(staticAssigned).toBeTruthy();
    http.verify();
  });
});
