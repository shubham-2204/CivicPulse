import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of, Subject } from 'rxjs';
import { PreferenceService } from '../../core/preferences/preference.service';
import { SessionService } from '../../core/session/session.service';
import { provideTestTransloco } from '../../../testing/transloco-testing';
import { MyReportsPageComponent } from './my-reports-page.component';

const i18n = {
  reports: {
    title: 'My reports',
    description: 'desc',
    counts: 'Counts',
    exportCsv: 'Export CSV',
    exportFailed: 'export fail',
    due: 'Target {{date}}',
    emptyActive: 'No active',
    emptyDeleted: 'No deleted',
    reportLink: 'Report',
    updated: 'Updated {{date}}',
    deletedAt: 'Deleted {{date}}',
    loadFailed: 'load fail',
    restoreFailed: 'restore fail',
    noticeDeleted: 'deleted notice',
    noticeRestored: 'restored notice',
  },
  tabs: { active: 'Active', deleted: 'Deleted' },
  catalogue: { categories: { ROADS: 'Roads' } },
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
  actions: { restoreSubmit: 'Restore' },
  tags: { anonymous: 'Anonymous' },
  common: {
    loading: 'Loading',
    previous: 'Prev',
    next: 'Next',
    pageStatus: 'Page {{page}} of {{total}}',
    pagination: 'Pagination',
    firstPage: 'first',
    lastPage: 'last',
    sending: 'Sending',
  },
  forms: { choose: 'Choose', clearSearch: 'Clear' },
};

describe('MyReportsPageComponent (IMP-126)', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [MyReportsPageComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        provideTestTransloco(i18n),
        {
          provide: ActivatedRoute,
          useValue: { queryParamMap: of(convertToParamMap({})) },
        },
        {
          provide: SessionService,
          useValue: {
            user: signal({ role: 'CITIZEN' }),
            limits: signal({ pageSize: 10 }),
          },
        },
        {
          provide: PreferenceService,
          useValue: { language: signal('en'), theme: signal('system') },
        },
      ],
    });
  });

  it('loads active reports and status counts', async () => {
    const fixture = TestBed.createComponent(MyReportsPageComponent);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    const req = http.expectOne((r) => r.url.includes('/api/v1/me/complaints'));
    req.flush({
      page: {
        items: [
          {
            id: 7,
            reference: 'CP-1',
            title: 'Pothole on main road',
            address: 'Near gate',
            status: 'REPORTED',
            overdue: false,
            dueAt: '2026-01-01T00:00:00Z',
            createdAt: '2026-01-01T00:00:00Z',
            updatedAt: '2026-01-01T00:00:00Z',
            category: { id: 1, code: 'ROADS', name: 'Roads' },
            department: { id: 1, code: 'ROADS', name: 'Roads' },
            zoneCode: 'OTHER',
            anonymous: false,
            assignedOfficerName: null,
          },
        ],
        page: 0,
        pageSize: 10,
        totalItems: 1,
        totalPages: 1,
      },
      counts: {
        REPORTED: 1,
        ASSIGNED: 0,
        IN_PROGRESS: 0,
        RESOLVED: 0,
        CLOSED: 0,
        REJECTED: 0,
      },
    });
    await fixture.whenStable();
    fixture.detectChanges();
    expect(fixture.componentInstance.activeItems().length).toBe(1);
    const root = fixture.nativeElement as HTMLElement;
    expect(root.querySelector('.cp-reports__list')).toBeTruthy();
    expect(root.querySelector('.cp-reports__title')?.textContent).toContain('Pothole on main road');
    expect(root.textContent).toContain('CP-1');
    expect(root.textContent).toContain('Target');
    expect(root.textContent).toContain('Export CSV');
    http.verify();
  });

  it('exports CSV with the current status and search filters', async () => {
    const fixture = TestBed.createComponent(MyReportsPageComponent);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http
      .expectOne((r) => r.url.includes('/api/v1/me/complaints'))
      .flush({
        page: {
          items: [],
          page: 0,
          pageSize: 10,
          totalItems: 0,
          totalPages: 0,
        },
        counts: {
          REPORTED: 0,
          ASSIGNED: 0,
          IN_PROGRESS: 0,
          RESOLVED: 0,
          CLOSED: 0,
          REJECTED: 0,
        },
      });
    await fixture.whenStable();
    fixture.componentInstance.status.set('REPORTED');
    fixture.componentInstance.query.set('pothole');
    const pending = fixture.componentInstance.exportCsv();
    const csv = http.expectOne((r) => r.url.includes('/api/v1/exports/complaints.csv'));
    expect(csv.request.params.get('status')).toBe('REPORTED');
    expect(csv.request.params.get('q')).toBe('pothole');
    csv.flush(new Blob(['reference'], { type: 'text/csv' }));
    await pending;
    http.verify();
  });

  it('keeps the newest reports list when an earlier response arrives last', async () => {
    const queryParamMap = new Subject<ReturnType<typeof convertToParamMap>>();
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      imports: [MyReportsPageComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        provideTestTransloco(i18n),
        { provide: ActivatedRoute, useValue: { queryParamMap } },
        {
          provide: SessionService,
          useValue: {
            user: signal({ role: 'CITIZEN' }),
            limits: signal({ pageSize: 10 }),
          },
        },
        {
          provide: PreferenceService,
          useValue: { language: signal('en'), theme: signal('system') },
        },
      ],
    });

    const fixture = TestBed.createComponent(MyReportsPageComponent);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    queryParamMap.next(convertToParamMap({ q: 'first' }));
    const first = http.expectOne((r) => r.url.includes('/api/v1/me/complaints'));
    queryParamMap.next(convertToParamMap({ q: 'second' }));
    expect(first.cancelled).toBe(true);
    http
      .expectOne((r) => r.url.includes('/api/v1/me/complaints'))
      .flush({
        page: {
          items: [
            {
              id: 8,
              reference: 'CP-2',
              title: 'Newest pothole',
              address: 'Near gate',
              status: 'REPORTED',
              overdue: false,
              dueAt: '2026-01-01T00:00:00Z',
              createdAt: '2026-01-01T00:00:00Z',
              updatedAt: '2026-01-01T00:00:00Z',
              category: { id: 1, code: 'ROADS', name: 'Roads' },
              department: { id: 1, code: 'ROADS', name: 'Roads' },
              zoneCode: 'OTHER',
              anonymous: false,
              assignedOfficerName: null,
            },
          ],
          page: 0,
          pageSize: 10,
          totalItems: 1,
          totalPages: 1,
        },
        counts: {
          REPORTED: 1,
          ASSIGNED: 0,
          IN_PROGRESS: 0,
          RESOLVED: 0,
          CLOSED: 0,
          REJECTED: 0,
        },
      });
    await fixture.whenStable();
    fixture.detectChanges();
    expect(fixture.componentInstance.activeItems()[0]?.title).toBe('Newest pothole');
    http.verify();
  });
});
