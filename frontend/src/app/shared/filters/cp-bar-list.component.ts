import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';

export interface CpBarListItem {
  label: string;
  value: number;
}

export interface CpWorkloadItem {
  label: string;
  open: number;
  overdue: number;
  closed: number;
}

@Component({
  selector: 'cp-bar-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe],
  template: `
    <section class="cp-bar-list" [attr.aria-labelledby]="titleId">
      <h3 class="cp-bar-list__title" [id]="titleId">{{ titleKey() | transloco }}</h3>
      @if (descriptionKey()) {
        <p class="cp-bar-list__desc">{{ descriptionKey()! | transloco }}</p>
      }

      @if (isEmpty()) {
        <p class="cp-bar-list__empty">{{ 'common.noData' | transloco }}</p>
      } @else if (workloadItems().length) {
        <ul class="cp-bar-list__rows">
          @for (item of sortedWorkload(); track item.label) {
            <li class="cp-bar-list__row" [attr.aria-label]="workloadName(item)">
              <span class="cp-bar-list__label">{{ item.label }}</span>
              <span class="cp-bar-list__track" aria-hidden="true">
                <span class="cp-bar-list__fill" [style.width.%]="barWidth(item.open)"></span>
              </span>
              <span class="cp-bar-list__values">
                {{ item.open }} / {{ item.overdue }} / {{ item.closed }}
              </span>
            </li>
          }
        </ul>
      } @else {
        <ul class="cp-bar-list__rows">
          @for (item of sortedItems(); track item.label) {
            <li class="cp-bar-list__row" [attr.aria-label]="item.label + ', ' + item.value">
              <span class="cp-bar-list__label">{{ item.label }}</span>
              <span class="cp-bar-list__track" aria-hidden="true">
                <span class="cp-bar-list__fill" [style.width.%]="barWidth(item.value)"></span>
              </span>
              <span class="cp-bar-list__value">{{ item.value }}</span>
            </li>
          }
        </ul>
      }
    </section>
  `,
  styles: `
    .cp-bar-list {
      padding: var(--cp-space-4);
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-bg-surface);
    }
    .cp-bar-list__title {
      margin: 0 0 var(--cp-space-2);
      font-size: var(--cp-font-size-h3);
    }
    .cp-bar-list__desc,
    .cp-bar-list__empty {
      margin: 0 0 var(--cp-space-3);
      color: var(--cp-color-text-secondary);
    }
    .cp-bar-list__rows {
      list-style: none;
      margin: 0;
      padding: 0;
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-2);
    }
    .cp-bar-list__row {
      display: grid;
      grid-template-columns: minmax(0, 40%) 1fr auto;
      gap: var(--cp-space-3);
      align-items: center;
      min-height: 2rem;
    }
    .cp-bar-list__label {
      overflow-wrap: anywhere;
    }
    .cp-bar-list__track {
      height: 0.5rem;
      border-radius: var(--cp-radius-pill);
      background: var(--cp-color-bar-track);
      overflow: hidden;
    }
    .cp-bar-list__fill {
      display: block;
      height: 100%;
      background: var(--cp-color-primary);
    }
    .cp-bar-list__value,
    .cp-bar-list__values {
      font-size: var(--cp-font-size-table-cell);
      font-variant-numeric: tabular-nums;
      white-space: nowrap;
    }
  `,
})
export class CpBarListComponent {
  readonly titleKey = input.required<string>();
  readonly descriptionKey = input<string | null>(null);
  readonly items = input<CpBarListItem[]>([]);
  readonly workloadItems = input<CpWorkloadItem[]>([]);

  readonly titleId = `cp-bar-list-${Math.random().toString(36).slice(2, 9)}`;

  readonly sortedItems = computed(() =>
    [...this.items()].sort((a, b) => b.value - a.value),
  );

  readonly sortedWorkload = computed(() =>
    [...this.workloadItems()].sort((a, b) => b.open - a.open),
  );

  readonly maxValue = computed(() => {
    if (this.workloadItems().length) {
      return Math.max(1, ...this.workloadItems().map((item) => item.open));
    }
    return Math.max(1, ...this.items().map((item) => item.value));
  });

  readonly isEmpty = computed(
    () => this.items().length === 0 && this.workloadItems().length === 0,
  );

  barWidth(value: number): number {
    return Math.round((value / this.maxValue()) * 100);
  }

  workloadName(item: CpWorkloadItem): string {
    return `${item.label}, ${item.open}, ${item.overdue}, ${item.closed}`;
  }
}
