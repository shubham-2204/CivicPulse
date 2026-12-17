import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { TranslocoService } from '@jsverse/transloco';
import { provideTestTransloco, seedTranslations } from '../../testing/transloco-testing';
import { CpBarListComponent } from './cp-bar-list.component';
import { CpFilterBarComponent } from './cp-filter-bar.component';

const translations = {
  common: { noData: 'No data' },
  charts: { byZone: 'By zone' },
  filters: {
    label: 'Filters',
    status: 'Status',
    category: 'Category',
    search: 'Search',
    searchAction: 'Search',
    clear: 'Clear',
    anyStatus: 'Any status',
    anyCategory: 'Any category',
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
};

describe('filter and bar list (IMP-096)', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CpBarListComponent, CpFilterBarComponent],
      providers: [provideZonelessChangeDetection(), ...provideTestTransloco(translations)],
    }).compileComponents();
    seedTranslations(TestBed.inject(TranslocoService), translations);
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

  it('emits search and shows Clear when filters are active', () => {
    const fixture = TestBed.createComponent(CpFilterBarComponent);
    fixture.componentRef.setInput('statusOptions', [
      { value: 'REPORTED', labelKey: 'status.chip.REPORTED' },
    ]);
    fixture.componentRef.setInput('query', 'pothole');
    let searched = '';
    fixture.componentInstance.searchSubmit.subscribe((value) => (searched = value));
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Clear');
    const form = (fixture.nativeElement as HTMLElement).querySelector('form')!;
    form.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
    expect(searched).toBe('pothole');
  });
});
