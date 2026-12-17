import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';

export interface CpTableColumn {
  id: string;
  headerKey: string;
  align?: 'start' | 'end';
  numeric?: boolean;
}

@Component({
  selector: 'cp-data-table',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, TranslocoPipe],
  template: `
    <div class="cp-table" [attr.data-presentation]="presentation()">
      <table class="cp-table__grid">
        <caption class="cp-table__caption">
          {{
            captionKey() | transloco
          }}
        </caption>
        <thead>
          <tr>
            @for (column of columns(); track column.id) {
              <th scope="col" [class.cp-table__numeric]="column.numeric">
                {{ column.headerKey | transloco }}
              </th>
            }
          </tr>
        </thead>
        <tbody>
          @for (row of rows(); track $index) {
            <tr>
              @for (column of columns(); track column.id) {
                <td [class.cp-table__numeric]="column.numeric">
                  @if (linkColumnId() === column.id && rowHref()) {
                    <a
                      class="cp-table__link"
                      [routerLink]="rowHref()!(row)"
                      [attr.title]="cell(row, column.id)"
                    >
                      {{ cell(row, column.id) }}
                    </a>
                  } @else {
                    <span [attr.title]="cell(row, column.id)">{{ cell(row, column.id) }}</span>
                  }
                </td>
              }
            </tr>
          }
        </tbody>
      </table>

      <ul class="cp-table__stack" [attr.aria-label]="captionKey() | transloco">
        @for (row of rows(); track $index) {
          <li class="cp-table__card">
            @if (rowHref(); as hrefFn) {
              <a class="cp-table__card-link" [routerLink]="hrefFn(row)">
                @for (column of columns(); track column.id) {
                  <div class="cp-table__pair">
                    <span class="cp-table__pair-label">{{ column.headerKey | transloco }}</span>
                    <span class="cp-table__pair-value">{{ cell(row, column.id) }}</span>
                  </div>
                }
              </a>
            } @else {
              @for (column of columns(); track column.id) {
                <div class="cp-table__pair">
                  <span class="cp-table__pair-label">{{ column.headerKey | transloco }}</span>
                  <span class="cp-table__pair-value">{{ cell(row, column.id) }}</span>
                </div>
              }
            }
          </li>
        }
      </ul>
    </div>
  `,
  styles: `
    :host {
      display: block;
      container-type: inline-size;
    }
    .cp-table__caption {
      position: absolute;
      width: 1px;
      height: 1px;
      overflow: hidden;
      clip: rect(0 0 0 0);
    }
    .cp-table__grid {
      width: 100%;
      border-collapse: collapse;
    }
    .cp-table__grid th,
    .cp-table__grid td {
      padding: var(--cp-space-3);
      border-bottom: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      text-align: start;
      font-size: var(--cp-font-size-table-cell);
    }
    .cp-table__grid th {
      background: var(--cp-color-bg-sunken);
      color: var(--cp-color-text-secondary);
      font-size: var(--cp-font-size-table-head);
      font-weight: var(--cp-font-weight-semibold);
    }
    .cp-table__grid tr:hover td {
      background: var(--cp-color-bg-row-hover);
    }
    .cp-table__numeric {
      text-align: end;
      font-variant-numeric: tabular-nums;
    }
    .cp-table__link {
      color: var(--cp-color-text-link);
      text-decoration: underline;
    }
    .cp-table__stack {
      display: none;
      list-style: none;
      margin: 0;
      padding: 0;
      gap: var(--cp-space-3);
    }
    .cp-table__card {
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-bg-surface);
      padding: var(--cp-space-3);
    }
    .cp-table__card-link {
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-2);
      min-height: var(--cp-table-row-comfortable);
      color: inherit;
      text-decoration: none;
    }
    .cp-table__pair-label {
      font-size: var(--cp-font-size-caption);
      color: var(--cp-color-text-muted);
    }
    .cp-table__pair-value {
      display: -webkit-box;
      -webkit-line-clamp: 3;
      -webkit-box-orient: vertical;
      overflow: hidden;
    }

    /* Auto: stacked below 40rem (container + viewport fallback). */
    @container (max-width: 39.99rem) {
      .cp-table[data-presentation='auto'] .cp-table__grid {
        display: none;
      }
      .cp-table[data-presentation='auto'] .cp-table__stack {
        display: flex;
        flex-direction: column;
      }
    }
    @media (max-width: 39.99rem) {
      .cp-table[data-presentation='auto'] .cp-table__grid {
        display: none;
      }
      .cp-table[data-presentation='auto'] .cp-table__stack {
        display: flex;
        flex-direction: column;
      }
    }

    .cp-table[data-presentation='stacked'] .cp-table__grid {
      display: none;
    }
    .cp-table[data-presentation='stacked'] .cp-table__stack {
      display: flex;
      flex-direction: column;
    }
    .cp-table[data-presentation='full'] .cp-table__stack,
    .cp-table[data-presentation='compact'] .cp-table__stack {
      display: none;
    }
  `,
})
export class CpDataTableComponent {
  readonly captionKey = input.required<string>();
  readonly columns = input<CpTableColumn[]>([]);
  readonly rows = input<Record<string, unknown>[]>([]);
  readonly linkColumnId = input<string | null>(null);
  readonly rowHref = input<((row: Record<string, unknown>) => string) | null>(null);
  /** Force presentation in tests; production default is container-driven auto. */
  readonly presentation = input<'auto' | 'full' | 'compact' | 'stacked'>('auto');

  cell(row: Record<string, unknown>, id: string): string {
    const value = row[id];
    return value == null ? '' : String(value);
  }
}
