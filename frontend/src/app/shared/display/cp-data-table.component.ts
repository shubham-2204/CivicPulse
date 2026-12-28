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
  templateUrl: './cp-data-table.component.html',
  styleUrl: './cp-data-table.component.css',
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
