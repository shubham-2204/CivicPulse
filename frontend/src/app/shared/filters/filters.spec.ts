import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { TranslocoService } from '@jsverse/transloco';
import { provideTestTransloco, seedTranslations } from '../../../testing/transloco-testing';
import { CpFilterBarComponent } from './cp-filter-bar.component';

const translations = {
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

describe('filter bar (IMP-096)', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CpFilterBarComponent],
      providers: [provideZonelessChangeDetection(), ...provideTestTransloco(translations)],
    }).compileComponents();
    seedTranslations(TestBed.inject(TranslocoService), translations);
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
