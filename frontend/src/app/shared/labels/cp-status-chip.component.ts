import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import type { ComplaintStatus } from '../../core/contracts/domain';
import { CpIconComponent } from '../icons/cp-icon.component';
import type { CpIconName } from '../icons/icon-registry';

export type { ComplaintStatus };

const STATUS_ICONS: Record<ComplaintStatus, CpIconName> = {
  REPORTED: 'status-reported',
  ASSIGNED: 'status-assigned',
  IN_PROGRESS: 'status-in-progress',
  RESOLVED: 'status-resolved',
  CLOSED: 'status-closed',
  REJECTED: 'status-rejected',
};

@Component({
  selector: 'cp-status-chip',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CpIconComponent, TranslocoPipe],
  templateUrl: './cp-status-chip.component.html',
  styleUrl: './cp-status-chip.component.css',
})
export class CpStatusChipComponent {
  readonly status = input.required<ComplaintStatus>();
  readonly size = input<'md' | 'lg'>('md');

  readonly icon = computed(() => STATUS_ICONS[this.status()]);
  readonly labelKey = computed(() => `status.chip.${this.status()}`);
}
