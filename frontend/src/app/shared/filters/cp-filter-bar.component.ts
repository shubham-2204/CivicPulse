import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  input,
  output,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslocoPipe } from '@jsverse/transloco';
import { CpButtonComponent } from '../actions/cp-button.component';
import { CpSelectComponent, type CpSelectOption } from '../forms/cp-select.component';
import { CpSearchFieldComponent } from '../forms/cp-search-field.component';

@Component({
  selector: 'cp-filter-bar',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    FormsModule,
    TranslocoPipe,
    CpButtonComponent,
    CpSelectComponent,
    CpSearchFieldComponent,
  ],
  templateUrl: './cp-filter-bar.component.html',
  styleUrl: './cp-filter-bar.component.css',
})
export class CpFilterBarComponent {
  readonly statusOptions = input<CpSelectOption[]>([]);
  readonly categoryOptions = input<CpSelectOption[]>([]);
  readonly status = input('');
  readonly category = input('');
  readonly query = input('');
  readonly resultAnnouncement = input<string | null>(null);

  readonly statusChange = output<string>();
  readonly categoryChange = output<string>();
  readonly searchSubmit = output<string>();
  readonly cleared = output<void>();

  readonly queryDraft = signal('');

  readonly hasActiveFilters = computed(
    () => !!this.status() || !!this.category() || !!this.query() || !!this.queryDraft(),
  );

  constructor() {
    effect(() => {
      this.queryDraft.set(this.query());
    });
  }

  onSearch(event: Event): void {
    event.preventDefault();
    this.searchSubmit.emit(this.queryDraft());
  }

  clear(): void {
    this.queryDraft.set('');
    this.statusChange.emit('');
    this.categoryChange.emit('');
    this.searchSubmit.emit('');
    this.cleared.emit();
  }
}
