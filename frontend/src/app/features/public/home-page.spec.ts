import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { PreferenceService } from '../../core/preferences/preference.service';
import { SessionService } from '../../core/session/session.service';
import { provideTestTransloco } from '../../../testing/transloco-testing';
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

type Role = 'CITIZEN' | 'OFFICER' | 'ADMINISTRATOR';

function fakeSession(resolved: boolean, role: Role | null) {
  return {
    resolved: signal(resolved),
    authenticated: signal(role !== null),
    user: signal<{ displayName: string; role: string; landingPath: string } | null>(
      role ? { displayName: 'User', role, landingPath: '/' } : null,
    ),
  };
}

function configure(session: ReturnType<typeof fakeSession>): void {
  TestBed.configureTestingModule({
    imports: [HomePageComponent],
    providers: [
      provideZonelessChangeDetection(),
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter([]),
      provideTestTransloco(i18n),
      { provide: SessionService, useValue: session },
      {
        provide: PreferenceService,
        useValue: { language: signal('en'), theme: signal('system') },
      },
    ],
  });
}

async function render() {
  const fixture = TestBed.createComponent(HomePageComponent);
  fixture.detectChanges();
  const http = TestBed.inject(HttpTestingController);
  http.expectOne('/api/v1/public/statistics').flush(stats);
  http.expectOne('/api/v1/catalogue').flush({
    departments: [{ id: 1, code: 'ROADS', name: 'Roads', enabled: true }],
    categories: [
      { id: 1, code: 'ROADS', name: 'Roads', departmentId: 1, targetHours: 168, iconCode: 'road' },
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
  http.verify();
  return { fixture, root: fixture.nativeElement as HTMLElement };
}

function reportCta(root: HTMLElement): HTMLAnchorElement | undefined {
  return [...root.querySelectorAll<HTMLAnchorElement>('a')].find((el) =>
    el.textContent?.includes('Report an issue'),
  );
}

describe('HomePageComponent (IMP-161)', () => {
  it('renders figures, catalogue, how it works, anonymity and zones', async () => {
    configure(fakeSession(true, null));
    const { root } = await render();
    expect(root.querySelector('#services')).toBeTruthy();
    expect(root.querySelector('#how-it-works')).toBeTruthy();
    expect(root.textContent).toContain('—');
    expect(root.textContent).toContain('How it works');
    expect(root.textContent).toContain('Anonymity');
    expect(root.textContent).toContain('Other areas');
    expect(root.querySelector('a[href="/track"]')).toBeTruthy();
  });

  it('offers a visitor "Report an issue" that leads to sign-in (G-02, DO-03)', async () => {
    configure(fakeSession(true, null));
    const { root } = await render();
    expect(reportCta(root)?.getAttribute('href')).toBe('/sign-in');
    const category = root.querySelector('a.cp-home__category') as HTMLAnchorElement;
    expect(category.getAttribute('href')).toBe('/report?category=ROADS');
  });

  it('offers a citizen "Report an issue" and catalogue links to SCR-05 (G-02)', async () => {
    configure(fakeSession(true, 'CITIZEN'));
    const { root } = await render();
    expect(reportCta(root)?.getAttribute('href')).toBe('/report');
    const category = root.querySelector('a.cp-home__category') as HTMLAnchorElement;
    expect(category.getAttribute('href')).toBe('/report?category=ROADS');
  });

  for (const role of ['OFFICER', 'ADMINISTRATOR'] as const) {
    it(`hides "Report an issue" and catalogue report links for ${role} (G-02)`, async () => {
      configure(fakeSession(true, role));
      const { root } = await render();
      expect(reportCta(root)).toBeUndefined();
      expect(root.querySelector('a[href^="/report"]')).toBeNull();
      expect(root.querySelector('a[href="/sign-in"]')).toBeNull();
      const info = root.querySelector('.cp-home__category--info');
      expect(info?.tagName).toBe('DIV');
      expect(info?.textContent).toContain('Roads');
      expect(info?.textContent).toContain('168 hours');
      expect(root.querySelector('a[href="/track"]')).toBeTruthy();
    });
  }

  it('shows no report action while the session is still being restored (G-02)', async () => {
    const session = fakeSession(false, null);
    configure(session);
    const { fixture, root } = await render();
    expect(reportCta(root)).toBeUndefined();
    expect(root.querySelector('a[href^="/report"]')).toBeNull();
    expect(root.querySelector('.cp-home__category--info')).toBeTruthy();

    session.resolved.set(true);
    session.authenticated.set(true);
    session.user.set({ displayName: 'Officer', role: 'OFFICER', landingPath: '/' });
    fixture.detectChanges();
    expect(reportCta(root)).toBeUndefined();

    session.user.set({ displayName: 'Citizen', role: 'CITIZEN', landingPath: '/' });
    fixture.detectChanges();
    expect(reportCta(root)?.getAttribute('href')).toBe('/report');
  });
});
