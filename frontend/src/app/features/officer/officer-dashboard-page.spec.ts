import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { PreferenceService } from '../../core/preference.service';
import { provideTestTransloco } from '../../testing/transloco-testing';
import { OfficerDashboardPageComponent } from './officer-dashboard-page.component';

const i18n = {
  officerDashboard: {
    title: 'Officer dashboard',
    description: 'desc',
    tileNew: 'New assignments',
    tileInProgress: 'In progress',
    tileAwaiting: 'Awaiting citizen check',
    tileOverdue: 'Past target',
    tileClosed: 'Verified closed',
    tileAverage: 'Average time to closure',
    hoursUnit: 'hours',
    needsAttention: 'Needs attention first',
    latest: 'Latest assignments',
    emptyAttention: 'None overdue',
    emptyLatest: 'None latest',
    loadFailed: 'fail',
  },
  catalogue: { categories: { ROADS: 'Roads' } },
  status: { OVERDUE: 'Overdue' },
  common: { loading: 'Loading' },
};

const listItem = {
  id: 9,
  reference: 'CP-DASH-O',
  title: 'Late assigned work',
  address: 'Street',
  status: 'ASSIGNED',
  overdue: true,
  dueAt: '2026-01-02T00:00:00Z',
  createdAt: '2026-01-01T00:00:00Z',
  updatedAt: '2026-01-01T00:00:00Z',
  category: { id: 1, code: 'ROADS', name: 'Roads' },
  department: { id: 1, code: 'ROADS', name: 'Roads' },
  zoneCode: 'ZONE_A',
  anonymous: false,
  assignedOfficerName: 'Desk Officer',
};

const dashboard = {
  tiles: {
    newAssignments: 3,
    inProgress: 4,
    awaitingCitizenCheck: 2,
    overdue: 1,
    verifiedClosed: 5,
    averageHoursToClosure: 10.5,
  },
  needsAttention: [listItem],
  latest: [{ ...listItem, id: 10, title: 'Newest assigned', overdue: false }],
};

describe('OfficerDashboardPageComponent (IMP-146)', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [OfficerDashboardPageComponent],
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

  it('renders API-40 figures and AF-02 tile links', async () => {
    const fixture = TestBed.createComponent(OfficerDashboardPageComponent);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/v1/officer/dashboard').flush(dashboard);
    await fixture.whenStable();
    fixture.detectChanges();
    const root = fixture.nativeElement as HTMLElement;
    expect(root.textContent).toContain('3');
    expect(root.textContent).toContain('10.5');
    expect(root.textContent).toContain('Late assigned work');
    expect(root.textContent).toContain('Newest assigned');
    const linked = [...root.querySelectorAll('a.cp-kpi')];
    expect(linked).toHaveLength(4);
    expect(linked.some((el) => el.textContent?.includes('New assignments'))).toBe(true);
    expect(linked.some((el) => el.textContent?.includes('In progress'))).toBe(true);
    expect(linked.some((el) => el.textContent?.includes('Awaiting citizen check'))).toBe(true);
    expect(linked.some((el) => el.textContent?.includes('Verified closed'))).toBe(true);
    const staticOverdue = [...root.querySelectorAll('div.cp-kpi')].find((el) =>
      el.textContent?.includes('Past target'),
    );
    expect(staticOverdue).toBeTruthy();
    const staticAverage = [...root.querySelectorAll('div.cp-kpi')].find((el) =>
      el.textContent?.includes('Average time to closure'),
    );
    expect(staticAverage).toBeTruthy();
    http.verify();
  });
});
