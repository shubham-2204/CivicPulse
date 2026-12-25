import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { PreferenceService } from '../../core/preferences/preference.service';
import { provideTestTransloco } from '../../../testing/transloco-testing';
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
    expect(root.querySelectorAll('a.cp-kpi')).toHaveLength(6);
    http.verify();
  });

  async function renderWith(view: typeof dashboard) {
    const fixture = TestBed.createComponent(OfficerDashboardPageComponent);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/v1/officer/dashboard').flush(view);
    await fixture.whenStable();
    fixture.detectChanges();
    http.verify();
    return fixture.nativeElement as HTMLElement;
  }

  function tile(root: HTMLElement, label: string): HTMLElement {
    const found = [...root.querySelectorAll<HTMLElement>('.cp-kpi')].find(
      (el) => el.querySelector('.cp-kpi__label')?.textContent?.trim() === label,
    );
    expect(found, label).toBeTruthy();
    return found!;
  }

  it('links every SCR-14 tile to its OD-3 destination (G-01)', async () => {
    const root = await renderWith(dashboard);
    const expected: [string, string][] = [
      ['New assignments', '/officer/work?status=ASSIGNED'],
      ['In progress', '/officer/work?status=IN_PROGRESS'],
      ['Awaiting citizen check', '/officer/work?status=RESOLVED'],
      ['Past target', '/officer/dashboard#needs-attention-heading'],
      ['Verified closed', '/officer/work?status=CLOSED'],
      ['Average time to closure', '/insights'],
    ];
    expect(root.querySelectorAll('div.cp-kpi')).toHaveLength(0);
    for (const [label, href] of expected) {
      const el = tile(root, label);
      expect(el.tagName, label).toBe('A');
      expect(el.getAttribute('href'), label).toBe(href);
      expect(el.getAttribute('aria-label'), label).toContain(label);
    }
    expect(root.querySelector('a[href^="/admin"]')).toBeNull();
  });

  it('moves focus to "Needs attention first" from the Past target tile', async () => {
    const root = await renderWith(dashboard);
    const heading = root.querySelector<HTMLElement>('#needs-attention-heading');
    expect(heading?.getAttribute('tabindex')).toBe('-1');
    document.body.appendChild(root);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    tile(root, 'Past target').click();
    expect(String(navigate.mock.calls[0]?.[0])).toBe('/officer/dashboard#needs-attention-heading');
    await new Promise((resolve) => setTimeout(resolve, 0));
    expect(document.activeElement).toBe(heading);
    root.remove();
  });

  it('renders the empty average as an em dash and a genuine zero as 0.0', async () => {
    const empty = await renderWith({
      ...dashboard,
      tiles: { ...dashboard.tiles, averageHoursToClosure: null as unknown as number },
    });
    expect(tile(empty, 'Average time to closure').textContent).toContain('—');
    const zero = await renderWith({
      ...dashboard,
      tiles: { ...dashboard.tiles, averageHoursToClosure: 0 },
    });
    expect(tile(zero, 'Average time to closure').textContent).toContain('0.0');
  });
});
