import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { PreferenceService } from '../../core/preferences/preference.service';
import { SessionService } from '../../core/session/session.service';
import { provideTestTransloco } from '../../../testing/transloco-testing';
import { OfficerWorkPageComponent } from './officer-work-page.component';

const i18n = {
  officerWork: {
    title: 'My work',
    description: 'desc',
    empty: 'Nothing is assigned to you.',
    caption: 'Assigned',
    colReference: 'Reference',
    colTitle: 'Title',
    colCategory: 'Category',
    colStatus: 'Status',
    colDue: 'Due',
    loadFailed: 'fail',
  },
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
  catalogue: { categories: { ROADS: 'Roads' } },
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
  },
  forms: { choose: 'Choose', clearSearch: 'Clear' },
  errors: {
    PAGE_INVALID: 'page',
    STATUS_FILTER_INVALID: 'status',
  },
};

const workItem = {
  id: 8,
  reference: 'CP-OFF-1',
  title: 'Assigned pothole',
  address: 'Street',
  status: 'ASSIGNED',
  overdue: true,
  dueAt: '2026-01-01T00:00:00Z',
  createdAt: '2026-01-01T00:00:00Z',
  updatedAt: '2026-01-01T00:00:00Z',
  category: { id: 1, code: 'ROADS', name: 'Roads' },
  department: { id: 1, code: 'ROADS', name: 'Roads' },
  zoneCode: 'ZONE_A',
  anonymous: false,
  assignedOfficerName: 'Desk Officer',
};

describe('OfficerWorkPageComponent (IMP-145)', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [OfficerWorkPageComponent],
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        provideTestTransloco(i18n),
        {
          provide: ActivatedRoute,
          useValue: { queryParamMap: of(convertToParamMap({ status: 'ASSIGNED', q: 'pothole' })) },
        },
        {
          provide: SessionService,
          useValue: { user: signal({ role: 'OFFICER' }), limits: signal({ pageSize: 10 }) },
        },
        {
          provide: PreferenceService,
          useValue: { language: signal('en'), theme: signal('system') },
        },
      ],
    });
  });

  it('loads the assigned list with status and search and hides the category filter', async () => {
    const fixture = TestBed.createComponent(OfficerWorkPageComponent);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    const req = http.expectOne((r) => r.url.includes('/api/v1/officer/complaints'));
    expect(req.request.params.get('status')).toBe('ASSIGNED');
    expect(req.request.params.get('q')).toBe('pothole');
    req.flush({
      items: [workItem],
      page: 0,
      pageSize: 10,
      totalItems: 1,
      totalPages: 1,
    });
    await fixture.whenStable();
    fixture.detectChanges();
    const root = fixture.nativeElement as HTMLElement;
    expect(root.textContent).toContain('Assigned pothole');
    expect(root.textContent).toContain('CP-OFF-1');
    expect(root.querySelector('#cp-filter-category')).toBeNull();
    http.verify();
  });

  it('shows the empty assigned-work message', async () => {
    const fixture = TestBed.createComponent(OfficerWorkPageComponent);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http
      .expectOne((r) => r.url.includes('/api/v1/officer/complaints'))
      .flush({
        items: [],
        page: 0,
        pageSize: 10,
        totalItems: 0,
        totalPages: 0,
      });
    await fixture.whenStable();
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Nothing is assigned to you.');
    http.verify();
  });
});
