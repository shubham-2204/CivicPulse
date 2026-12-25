import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import type { ComplaintPriority } from '../../core/contracts/domain';
import { CpIconComponent } from '../icons/cp-icon.component';
import type { CpIconName } from '../icons/icon-registry';

export type { ComplaintPriority };

const PRIORITY_ICONS: Record<ComplaintPriority, CpIconName> = {
  HIGH: 'priority-high',
  MEDIUM: 'priority-medium',
  LOW: 'priority-low',
};

@Component({
  selector: 'cp-priority-chip',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CpIconComponent, TranslocoPipe],
  templateUrl: './cp-priority-chip.component.html',
  styleUrl: './cp-priority-chip.component.css',
})
export class CpPriorityChipComponent {
  readonly priority = input.required<ComplaintPriority>();

  readonly icon = computed(() => PRIORITY_ICONS[this.priority()]);
  readonly labelKey = computed(() => `priority.${this.priority()}`);
}
