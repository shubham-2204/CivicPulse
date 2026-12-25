import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { PreferenceService } from '../../core/preferences/preference.service';
import { provideTestTransloco } from '../../../testing/transloco-testing';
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

describe('AdminDashboardPageComponent', () => {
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

  async function renderWith(view: typeof dashboard) {
    const fixture = TestBed.createComponent(AdminDashboardPageComponent);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/v1/admin/dashboard').flush(view);
    http.expectOne('/api/v1/zones').flush(null);
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.componentInstance.loading()).toBe(false);
    });
    fixture.detectChanges();
    http.verify();
    return { fixture, root: fixture.nativeElement as HTMLElement };
  }

  function tile(root: HTMLElement, label: string): HTMLElement {
    const found = [...root.querySelectorAll<HTMLElement>('.cp-kpi')].find((el) =>
      el.textContent?.includes(label),
    );
    expect(found, label).toBeTruthy();
    return found!;
  }

  it('links every administrator dashboard tile to its destination', async () => {
    const { root } = await renderWith(dashboard);
    const expected: [string, string][] = [
      ['All complaints', '/admin/reports'],
      ['Awaiting review', '/admin/reports?status=REPORTED'],
      ['Assigned or in progress', '/admin/reports'],
      ['Past target time', '/admin/dashboard#overdue-heading'],
      ['Verified closed', '/admin/reports?status=CLOSED'],
      ['Average time to verified fix', '/insights'],
      ['Active officers', '/admin/officers'],
    ];
    expect(root.querySelectorAll('a.cp-kpi')).toHaveLength(expected.length);
    expect(root.querySelectorAll('div.cp-kpi')).toHaveLength(0);
    for (const [label, href] of expected) {
      const el = tile(root, label);
      expect(el.tagName, label).toBe('A');
      expect(el.getAttribute('href'), label).toBe(href);
      expect(el.getAttribute('aria-label'), label).toContain(label);
    }
    expect(tile(root, 'Assigned or in progress').getAttribute('href')).not.toContain('status=');
  });

  it('gives the Past target tile a focusable in-page target and moves focus there', async () => {
    const { root } = await renderWith(dashboard);
    const heading = root.querySelector<HTMLElement>('#overdue-heading');
    expect(heading?.getAttribute('tabindex')).toBe('-1');
    document.body.appendChild(root);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    tile(root, 'Past target time').click();
    expect(String(navigate.mock.calls[0]?.[0])).toBe('/admin/dashboard#overdue-heading');
    await new Promise((resolve) => setTimeout(resolve, 0));
    expect(document.activeElement).toBe(heading);
    root.remove();
  });

  it('renders the empty average as an em dash and a genuine zero as 0.0', async () => {
    const empty = await renderWith({
      ...dashboard,
      tiles: { ...dashboard.tiles, averageHoursToClosure: null as unknown as number },
    });
    expect(tile(empty.root, 'Average time to verified fix').textContent).toContain('—');
    const zero = await renderWith({
      ...dashboard,
      tiles: { ...dashboard.tiles, averageHoursToClosure: 0 },
    });
    const zeroTile = tile(zero.root, 'Average time to verified fix');
    expect(zeroTile.textContent).toContain('0.0');
    expect(zeroTile.textContent).not.toContain('—');
  });

  it('renders administrator dashboard figures and tile links', async () => {
    const fixture = TestBed.createComponent(AdminDashboardPageComponent);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/v1/admin/dashboard').flush(dashboard);
    http.expectOne('/api/v1/zones').flush({
      zones: [
        {
          code: 'ZONE_A',
          nameEn: 'Fixture Zone',
          nameHi: 'Fixture Zone',
          centre: { lat: 26.9, lon: 75.8 },
          localityCount: 1,
        },
      ],
      other: { code: 'OTHER', nameEn: 'Other areas', nameHi: 'Other areas' },
    });
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.componentInstance.loading()).toBe(false);
    });
    fixture.detectChanges();
    const root = fixture.nativeElement as HTMLElement;
    expect(root.textContent).toContain('12');
    expect(root.textContent).toContain('10.5');
    expect(root.textContent).toContain('Needs review');
    expect(root.textContent).toContain('1 of 2');
    expect(root.textContent).toContain('Past due pothole');
    expect(root.textContent).toContain('Overdue');
    expect(root.querySelectorAll('a.cp-kpi')).toHaveLength(7);
    http.verify();
  });
});
