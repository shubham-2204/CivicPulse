import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of, Subject } from 'rxjs';
import { PreferenceService } from '../../core/preferences/preference.service';
import { SessionService } from '../../core/session/session.service';
import { provideTestTransloco } from '../../../testing/transloco-testing';
import { AdminReportsPageComponent } from './admin-reports-page.component';

const i18n = {
  adminReports: {
    title: 'All reports',
    description: 'desc',
    empty: 'None',
    caption: 'Queue',
    colReference: 'Reference',
    colTitle: 'Title',
    colCategory: 'Category',
    colDepartment: 'Department',
    colStatus: 'Status',
    colOfficer: 'Officer',
    colDue: 'Due',
    loadFailed: 'fail',
  },
  reports: { exportCsv: 'Export CSV', exportFailed: 'export fail' },
  status: {
    REPORTED: 'Reported',
    ASSIGNED: 'Assigned',
    IN_PROGRESS: 'In progress',
    RESOLVED: 'Resolved',
    CLOSED: 'Closed',
    REJECTED: 'Rejected',
    OVERDUE: 'Overdue',
    chip: {
      REPORTED: 'Reported',
      ASSIGNED: 'Assigned',
      IN_PROGRESS: 'In progress',
      RESOLVED: 'Resolved',
      CLOSED: 'Closed',
      REJECTED: 'Rejected',
    },
  },
  catalogue: {
    categories: { ROADS: 'Roads' },
    departments: { ROADS: 'Roads' },
  },
  filters: {
    label: 'Filters',
    status: 'Status',
    category: 'Category',
    search: 'Search',
    searchAction: 'Search',
    clear: 'Clear',
    anyStatus: 'Any',
    anyCategory: 'Any',
  },
  tags: { anonymous: 'Anonymous' },
  common: {
    loading: 'Loading',
    previous: 'Prev',
    next: 'Next',
    pageStatus: 'Page {{page}} of {{total}}',
    pagination: 'Pagination',
    firstPage: 'first',
    lastPage: 'last',
    notAvailable: 'n/a',
    sending: 'Sending',
  },
  forms: { choose: 'Choose', clearSearch: 'Clear' },
  errors: {
    PAGE_INVALID: 'page',
    STATUS_FILTER_INVALID: 'status',
    CATEGORY_INVALID: 'category',
  },
};

describe('AdminReportsPageComponent (IMP-135)', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [AdminReportsPageComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        provideTestTransloco(i18n),
        {
          provide: ActivatedRoute,
          useValue: { queryParamMap: of(convertToParamMap({ status: 'REPORTED' })) },
        },
        {
          provide: SessionService,
          useValue: { user: signal({ role: 'ADMINISTRATOR' }), limits: signal({ pageSize: 10 }) },
        },
        {
          provide: PreferenceService,
          useValue: { language: signal('en'), theme: signal('system') },
        },
      ],
    });
  });

  it('loads the admin queue with the status filter', async () => {
    const fixture = TestBed.createComponent(AdminReportsPageComponent);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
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
    const req = http.expectOne((r) => r.url.includes('/api/v1/admin/complaints'));
    expect(req.request.params.get('status')).toBe('REPORTED');
    req.flush({
      items: [
        {
          id: 4,
          reference: 'CP-ADM-1',
          title: 'Queue item',
          address: 'Street',
          status: 'REPORTED',
          overdue: true,
          dueAt: '2026-01-01T00:00:00Z',
          createdAt: '2026-01-01T00:00:00Z',
          updatedAt: '2026-01-01T00:00:00Z',
          category: { id: 1, code: 'ROADS', name: 'Roads' },
          department: { id: 1, code: 'ROADS', name: 'Roads' },
          zoneCode: 'ZONE_A',
          anonymous: false,
          assignedOfficerName: null,
        },
      ],
      page: 0,
      pageSize: 10,
      totalItems: 1,
      totalPages: 1,
    });
    await fixture.whenStable();
    fixture.detectChanges();
    const root = fixture.nativeElement as HTMLElement;
    expect(root.textContent).toContain('Queue item');
    expect(root.textContent).toContain('CP-ADM-1');
    expect(root.textContent).toContain('Export CSV');
    http.verify();
  });

  it('exports CSV with the current status, category and search filters', async () => {
    const fixture = TestBed.createComponent(AdminReportsPageComponent);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/v1/catalogue').flush({ departments: [], categories: [] });
    http
      .expectOne((r) => r.url.includes('/api/v1/admin/complaints'))
      .flush({
        items: [],
        page: 0,
        pageSize: 10,
        totalItems: 0,
        totalPages: 0,
      });
    await fixture.whenStable();
    fixture.componentInstance.status.set('REPORTED');
    fixture.componentInstance.categoryId.set('1');
    fixture.componentInstance.query.set('queue');
    const pending = fixture.componentInstance.exportCsv();
    const csv = http.expectOne((r) => r.url.includes('/api/v1/exports/complaints.csv'));
    expect(csv.request.params.get('status')).toBe('REPORTED');
    expect(csv.request.params.get('categoryId')).toBe('1');
    expect(csv.request.params.get('q')).toBe('queue');
    csv.flush(new Blob(['reference'], { type: 'text/csv' }));
    await pending;
    http.verify();
  });

  it('keeps the newest admin queue when an earlier response arrives last', async () => {
    const queryParamMap = new Subject<ReturnType<typeof convertToParamMap>>();
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      imports: [AdminReportsPageComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        provideTestTransloco(i18n),
        { provide: ActivatedRoute, useValue: { queryParamMap } },
        {
          provide: SessionService,
          useValue: { user: signal({ role: 'ADMINISTRATOR' }), limits: signal({ pageSize: 10 }) },
        },
        {
          provide: PreferenceService,
          useValue: { language: signal('en'), theme: signal('system') },
        },
      ],
    });

    const fixture = TestBed.createComponent(AdminReportsPageComponent);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/v1/catalogue').flush({ departments: [], categories: [] });
    queryParamMap.next(convertToParamMap({ q: 'first' }));
    const first = http.expectOne((r) => r.url.includes('/api/v1/admin/complaints'));
    queryParamMap.next(convertToParamMap({ q: 'second' }));
    expect(first.cancelled).toBe(true);
    http
      .expectOne((r) => r.url.includes('/api/v1/admin/complaints'))
      .flush({
        items: [
          {
            id: 4,
            reference: 'CP-ADM-2',
            title: 'Newest queue item',
            address: 'Street',
            status: 'REPORTED',
            overdue: false,
            dueAt: '2026-01-01T00:00:00Z',
            createdAt: '2026-01-01T00:00:00Z',
            updatedAt: '2026-01-01T00:00:00Z',
            category: { id: 1, code: 'ROADS', name: 'Roads' },
            department: { id: 1, code: 'ROADS', name: 'Roads' },
            zoneCode: 'ZONE_A',
            anonymous: false,
            assignedOfficerName: null,
          },
        ],
        page: 0,
        pageSize: 10,
        totalItems: 1,
        totalPages: 1,
      });
    await fixture.whenStable();
    fixture.detectChanges();
    expect(fixture.componentInstance.items()[0]?.title).toBe('Newest queue item');
    http.verify();
  });
});
