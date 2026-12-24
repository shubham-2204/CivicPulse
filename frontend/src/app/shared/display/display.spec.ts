import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { TranslocoService } from '@jsverse/transloco';
import { provideTestTransloco, seedTranslations } from '../../../testing/transloco-testing';
import { CpBarListComponent } from './cp-bar-list.component';
import { CpCardComponent } from './cp-card.component';
import { CpDataTableComponent } from './cp-data-table.component';
import { CpDetailListComponent } from './cp-detail-list.component';
import { CpKpiTileComponent } from './cp-kpi-tile.component';
import { CpPaginationComponent } from './cp-pagination.component';
import { CpTabsComponent } from './cp-tabs.component';

const translations = {
  common: {
    previous: 'Previous',
    next: 'Next',
    pageStatus: 'Page {{page}} of {{total}}',
    firstPage: 'Already on the first page',
    lastPage: 'Already on the last page',
    pagination: 'Pagination',
    notAvailable: 'Not available',
    noData: 'No data',
  },
  charts: { byZone: 'By zone' },
  kpi: { awaiting: 'Awaiting review' },
  table: { caption: 'Reports', reference: 'Reference', title: 'Title' },
  tabs: { active: 'Active reports', deleted: 'Deleted reports' },
  detail: { zone: 'Zone' },
};

describe('display components (IMP-093)', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [
        CpCardComponent,
        CpKpiTileComponent,
        CpDataTableComponent,
        CpPaginationComponent,
        CpTabsComponent,
        CpDetailListComponent,
        CpBarListComponent,
      ],
      providers: [
        provideZonelessChangeDetection(),
        provideRouter([]),
        ...provideTestTransloco(translations),
      ],
    }).compileComponents();
    seedTranslations(TestBed.inject(TranslocoService), translations);
  });

  it('renders an interactive card as a single link', () => {
    const fixture = TestBed.createComponent(CpCardComponent);
    fixture.componentRef.setInput('variant', 'interactive');
    fixture.componentRef.setInput('href', '/community/issues/1');
    fixture.componentRef.setInput('selected', true);
    fixture.detectChanges();
    const link = (fixture.nativeElement as HTMLElement).querySelector('a.cp-card');
    expect(link).toBeTruthy();
    expect(link?.classList.contains('cp-card--selected')).toBe(true);
  });

  it('exposes KPI filter pressed state and static group role', () => {
    const filter = TestBed.createComponent(CpKpiTileComponent);
    filter.componentRef.setInput('variant', 'filter');
    filter.componentRef.setInput('value', 4);
    filter.componentRef.setInput('labelKey', 'kpi.awaiting');
    filter.componentRef.setInput('pressed', true);
    filter.detectChanges();
    const button = (filter.nativeElement as HTMLElement).querySelector('button')!;
    expect(button.getAttribute('aria-pressed')).toBe('true');
    expect(button.getAttribute('aria-label')).toContain('4');

    const staticTile = TestBed.createComponent(CpKpiTileComponent);
    staticTile.componentRef.setInput('variant', 'static');
    staticTile.componentRef.setInput('value', 2);
    staticTile.componentRef.setInput('labelKey', 'kpi.awaiting');
    staticTile.detectChanges();
    expect((staticTile.nativeElement as HTMLElement).querySelector('[role="group"]')).toBeTruthy();
    expect((staticTile.nativeElement as HTMLElement).querySelector('a,button')).toBeNull();
  });

  it('renders a linked KPI as one keyboard-reachable link with query and fragment (G-01)', async () => {
    const query = TestBed.createComponent(CpKpiTileComponent);
    query.componentRef.setInput('variant', 'linked');
    query.componentRef.setInput('value', 3);
    query.componentRef.setInput('labelKey', 'kpi.awaiting');
    query.componentRef.setInput('routerLink', '/admin/reports');
    query.componentRef.setInput('queryParams', { status: 'REPORTED' });
    query.detectChanges();
    const link = (query.nativeElement as HTMLElement).querySelector('a.cp-kpi')!;
    expect(link.getAttribute('href')).toBe('/admin/reports?status=REPORTED');
    expect(link.getAttribute('aria-label')).toBe('Awaiting review, 3');
    expect(link.hasAttribute('tabindex')).toBe(false);

    const host = document.createElement('div');
    host.innerHTML = '<h2 id="kpi-target" tabindex="-1">Target</h2>';
    document.body.appendChild(host);
    const anchor = TestBed.createComponent(CpKpiTileComponent);
    anchor.componentRef.setInput('variant', 'linked');
    anchor.componentRef.setInput('value', 1);
    anchor.componentRef.setInput('labelKey', 'kpi.awaiting');
    anchor.componentRef.setInput('routerLink', '/admin/dashboard');
    anchor.componentRef.setInput('fragment', 'kpi-target');
    anchor.detectChanges();
    const anchorLink = (anchor.nativeElement as HTMLElement).querySelector('a.cp-kpi')!;
    expect(anchorLink.getAttribute('href')).toBe('/admin/dashboard#kpi-target');
    vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    (anchorLink as HTMLAnchorElement).click();
    await new Promise((resolve) => setTimeout(resolve, 0));
    expect(document.activeElement?.id).toBe('kpi-target');
    host.remove();
  });

  it('renders table headers and stacked presentation', () => {
    const fixture = TestBed.createComponent(CpDataTableComponent);
    fixture.componentRef.setInput('captionKey', 'table.caption');
    fixture.componentRef.setInput('columns', [
      { id: 'reference', headerKey: 'table.reference' },
      { id: 'title', headerKey: 'table.title' },
    ]);
    fixture.componentRef.setInput('rows', [{ reference: 'CP-1', title: 'Pothole' }]);
    fixture.componentRef.setInput('presentation', 'full');
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('th[scope="col"]')).toBeTruthy();

    fixture.componentRef.setInput('presentation', 'stacked');
    fixture.detectChanges();
    const list = (fixture.nativeElement as HTMLElement).querySelector('ul.cp-table__stack');
    expect(list?.getAttribute('aria-label')).toBe('Reports');
  });

  it('disables previous on the first page and emits page changes', () => {
    const fixture = TestBed.createComponent(CpPaginationComponent);
    fixture.componentRef.setInput('page', 1);
    fixture.componentRef.setInput('totalPages', 3);
    let emitted = 0;
    fixture.componentInstance.pageChange.subscribe((page) => (emitted = page));
    fixture.detectChanges();
    const buttons = (fixture.nativeElement as HTMLElement).querySelectorAll('button');
    expect(buttons[0]?.disabled).toBe(true);
    buttons[1]?.click();
    expect(emitted).toBe(2);
  });

  it('moves tab selection with ArrowRight', () => {
    const fixture = TestBed.createComponent(CpTabsComponent);
    fixture.componentRef.setInput('tabs', [
      { id: 'active', labelKey: 'tabs.active' },
      { id: 'deleted', labelKey: 'tabs.deleted' },
    ]);
    fixture.componentRef.setInput('activeId', 'active');
    let next = '';
    fixture.componentInstance.activeIdChange.subscribe((id) => (next = id));
    fixture.detectChanges();
    const list = (fixture.nativeElement as HTMLElement).querySelector('[role="tablist"]')!;
    list.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight', bubbles: true }));
    expect(next).toBe('deleted');
  });

  it('shows detail list placeholders', () => {
    const fixture = TestBed.createComponent(CpDetailListComponent);
    fixture.componentRef.setInput('items', [{ labelKey: 'detail.zone', value: null }]);
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Not available');
  });

  it('prints bar values as text and an empty message', () => {
    const fixture = TestBed.createComponent(CpBarListComponent);
    fixture.componentRef.setInput('titleKey', 'charts.byZone');
    fixture.componentRef.setInput('items', [
      { label: 'Zone A', value: 10 },
      { label: 'Zone B', value: 4 },
    ]);
    fixture.detectChanges();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Zone A');
    expect(text).toContain('10');
    expect((fixture.nativeElement as HTMLElement).querySelector('.cp-bar-list__fill')).toBeTruthy();

    const empty = TestBed.createComponent(CpBarListComponent);
    empty.componentRef.setInput('titleKey', 'charts.byZone');
    empty.componentRef.setInput('items', []);
    empty.detectChanges();
    expect((empty.nativeElement as HTMLElement).textContent).toContain('No data');
  });

  it('shows workload numbers', () => {
    const fixture = TestBed.createComponent(CpBarListComponent);
    fixture.componentRef.setInput('titleKey', 'charts.byZone');
    fixture.componentRef.setInput('workloadItems', [
      { label: 'Roads', open: 5, overdue: 2, closed: 1 },
    ]);
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('5 / 2 / 1');
  });
});
