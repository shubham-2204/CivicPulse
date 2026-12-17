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
  template: `
    <form
      class="cp-filter-bar"
      role="search"
      [attr.aria-label]="'filters.label' | transloco"
      (submit)="onSearch($event)"
    >
      <div class="cp-filter-bar__field">
        <label class="cp-filter-bar__label" for="cp-filter-status">{{
          'filters.status' | transloco
        }}</label>
        <cp-select
          controlId="cp-filter-status"
          [options]="statusOptions()"
          [placeholderKey]="'filters.anyStatus'"
          [ngModel]="status()"
          (ngModelChange)="statusChange.emit($event)"
          [ngModelOptions]="{ standalone: true }"
        />
      </div>

      @if (categoryOptions().length) {
        <div class="cp-filter-bar__field">
          <label class="cp-filter-bar__label" for="cp-filter-category">{{
            'filters.category' | transloco
          }}</label>
          <cp-select
            controlId="cp-filter-category"
            [options]="categoryOptions()"
            [placeholderKey]="'filters.anyCategory'"
            [ngModel]="category()"
            (ngModelChange)="categoryChange.emit($event)"
            [ngModelOptions]="{ standalone: true }"
          />
        </div>
      }

      <div class="cp-filter-bar__field cp-filter-bar__field--search">
        <label class="cp-filter-bar__label" for="cp-filter-query">{{
          'filters.search' | transloco
        }}</label>
        <cp-search-field
          controlId="cp-filter-query"
          [visibleLabel]="'filters.search' | transloco"
          [ngModel]="queryDraft()"
          (ngModelChange)="queryDraft.set($event)"
          [ngModelOptions]="{ standalone: true }"
        />
      </div>

      <div class="cp-filter-bar__actions">
        <cp-button type="submit" variant="primary">{{
          'filters.searchAction' | transloco
        }}</cp-button>
        @if (hasActiveFilters()) {
          <cp-button type="button" variant="tertiary" (click)="clear()">
            {{ 'filters.clear' | transloco }}
          </cp-button>
        }
      </div>

      @if (resultAnnouncement()) {
        <p class="cp-filter-bar__live" aria-live="polite">{{ resultAnnouncement() }}</p>
      }
    </form>
  `,
  styles: `
    :host {
      display: block;
      container-type: inline-size;
    }
    .cp-filter-bar {
      display: flex;
      flex-wrap: wrap;
      gap: var(--cp-space-4);
      align-items: flex-end;
    }
    .cp-filter-bar__field {
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-1);
      min-width: 14rem;
    }
    .cp-filter-bar__field--search {
      flex: 1;
      min-width: 16rem;
    }
    .cp-filter-bar__label {
      font-size: var(--cp-font-size-label);
      font-weight: var(--cp-font-weight-semibold);
    }
    .cp-filter-bar__actions {
      display: flex;
      flex-wrap: wrap;
      gap: var(--cp-space-3);
      align-items: center;
    }
    .cp-filter-bar__live {
      width: 100%;
      margin: 0;
      font-size: var(--cp-font-size-caption);
      color: var(--cp-color-text-muted);
    }
    @container (max-width: 39.99rem) {
      .cp-filter-bar__field,
      .cp-filter-bar__field--search {
        width: 100%;
        min-width: 0;
      }
    }
  `,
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
