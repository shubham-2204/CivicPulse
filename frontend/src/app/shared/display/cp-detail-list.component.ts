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
  templateUrl: './cp-detail-list.component.html',
  styleUrl: './cp-detail-list.component.css',
})
export class CpDetailListComponent {
  readonly items = input<CpDetailListItem[]>([]);
}
