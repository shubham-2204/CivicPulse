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
  templateUrl: './cp-bar-list.component.html',
  styleUrl: './cp-bar-list.component.css',
})
export class CpBarListComponent {
  readonly titleKey = input.required<string>();
  readonly descriptionKey = input<string | null>(null);
  readonly items = input<CpBarListItem[]>([]);
  readonly workloadItems = input<CpWorkloadItem[]>([]);

  readonly titleId = `cp-bar-list-${Math.random().toString(36).slice(2, 9)}`;

  readonly sortedItems = computed(() => [...this.items()].sort((a, b) => b.value - a.value));

  readonly sortedWorkload = computed(() =>
    [...this.workloadItems()].sort((a, b) => b.open - a.open),
  );

  readonly maxValue = computed(() => {
    if (this.workloadItems().length) {
      return Math.max(1, ...this.workloadItems().map((item) => item.open));
    }
    return Math.max(1, ...this.items().map((item) => item.value));
  });

  readonly isEmpty = computed(() => this.items().length === 0 && this.workloadItems().length === 0);

  barWidth(value: number): number {
    return Math.round((value / this.maxValue()) * 100);
  }

  workloadName(item: CpWorkloadItem): string {
    return `${item.label}, ${item.open}, ${item.overdue}, ${item.closed}`;
  }
}
