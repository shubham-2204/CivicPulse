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
  template: `
    <span class="cp-priority-chip" [attr.data-priority]="priority()">
      <cp-icon [name]="icon()" size="sm" />
      <span>{{ labelKey() | transloco }}</span>
    </span>
  `,
  styles: `
    .cp-priority-chip {
      display: inline-flex;
      align-items: center;
      gap: var(--cp-space-1h);
      min-height: var(--cp-chip-height);
      padding: 0 var(--cp-space-2);
      border-radius: var(--cp-radius-pill);
      border: 1.5px solid currentColor;
      background: transparent;
      font-size: var(--cp-font-size-label);
      font-weight: var(--cp-font-weight-semibold);
    }
    .cp-priority-chip[data-priority='HIGH'] {
      color: var(--cp-color-priority-high-text);
    }
    .cp-priority-chip[data-priority='MEDIUM'] {
      color: var(--cp-color-priority-medium-text);
    }
    .cp-priority-chip[data-priority='LOW'] {
      color: var(--cp-color-priority-low-text);
    }
  `,
})
export class CpPriorityChipComponent {
  readonly priority = input.required<ComplaintPriority>();

  readonly icon = computed(() => PRIORITY_ICONS[this.priority()]);
  readonly labelKey = computed(() => `priority.${this.priority()}`);
}
