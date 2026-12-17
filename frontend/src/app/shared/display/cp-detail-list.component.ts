import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';

export interface CpDetailListItem {
  labelKey: string;
  value: string | null;
  placeholderKey?: string;
}

@Component({
  selector: 'cp-detail-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe],
  template: `
    <dl class="cp-detail-list">
      @for (item of items(); track item.labelKey) {
        <div class="cp-detail-list__row">
          <dt>{{ item.labelKey | transloco }}</dt>
          <dd>
            @if (item.value) {
              {{ item.value }}
            } @else {
              {{ (item.placeholderKey ?? 'common.notAvailable') | transloco }}
            }
          </dd>
        </div>
      }
    </dl>
  `,
  styles: `
    :host {
      display: block;
      container-type: inline-size;
    }
    .cp-detail-list {
      margin: 0;
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-3);
    }
    .cp-detail-list__row {
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-1);
    }
    dt {
      font-size: var(--cp-font-size-label);
      color: var(--cp-color-text-muted);
      font-weight: var(--cp-font-weight-semibold);
    }
    dd {
      margin: 0;
      color: var(--cp-color-text-primary);
      overflow-wrap: anywhere;
    }
    @container (min-width: 40rem) {
      .cp-detail-list__row {
        display: grid;
        grid-template-columns: 12rem 1fr;
        gap: var(--cp-space-4);
        align-items: baseline;
      }
    }
    @media (min-width: 40rem) {
      .cp-detail-list__row {
        display: grid;
        grid-template-columns: 12rem 1fr;
        gap: var(--cp-space-4);
        align-items: baseline;
      }
    }
  `,
})
export class CpDetailListComponent {
  readonly items = input<CpDetailListItem[]>([]);
}
