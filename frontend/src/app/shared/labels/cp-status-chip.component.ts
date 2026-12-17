import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { CpIconComponent } from '../icons/cp-icon.component';
import type { CpIconName } from '../icons/icon-registry';

export type ComplaintStatus =
  | 'REPORTED'
  | 'ASSIGNED'
  | 'IN_PROGRESS'
  | 'RESOLVED'
  | 'CLOSED'
  | 'REJECTED';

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
  template: `
    <span
      class="cp-status-chip"
      [class.cp-status-chip--lg]="size() === 'lg'"
      [attr.data-status]="status()"
    >
      <cp-icon [name]="icon()" size="sm" />
      <span class="cp-status-chip__label">{{ labelKey() | transloco }}</span>
    </span>
  `,
  styles: `
    .cp-status-chip {
      display: inline-flex;
      align-items: center;
      gap: var(--cp-space-1h);
      min-height: var(--cp-chip-height);
      padding: 0 var(--cp-space-2);
      border-radius: var(--cp-radius-pill);
      border: var(--cp-border-width-1) solid transparent;
      font-size: var(--cp-font-size-label);
      font-weight: var(--cp-font-weight-semibold);
      line-height: var(--cp-line-height-label);
      white-space: normal;
    }
    .cp-status-chip--lg {
      min-height: 2rem;
    }
    .cp-status-chip[data-status='REPORTED'] {
      color: var(--cp-color-status-reported-text);
      background: var(--cp-color-status-reported-bg);
      border-color: var(--cp-color-status-reported-border);
    }
    .cp-status-chip[data-status='ASSIGNED'] {
      color: var(--cp-color-status-assigned-text);
      background: var(--cp-color-status-assigned-bg);
      border-color: var(--cp-color-status-assigned-border);
    }
    .cp-status-chip[data-status='IN_PROGRESS'] {
      color: var(--cp-color-status-in-progress-text);
      background: var(--cp-color-status-in-progress-bg);
      border-color: var(--cp-color-status-in-progress-border);
    }
    .cp-status-chip[data-status='RESOLVED'] {
      color: var(--cp-color-status-resolved-text);
      background: var(--cp-color-status-resolved-bg);
      border-color: var(--cp-color-status-resolved-border);
    }
    .cp-status-chip[data-status='CLOSED'] {
      color: var(--cp-color-status-closed-text);
      background: var(--cp-color-status-closed-bg);
      border-color: var(--cp-color-status-closed-border);
    }
    .cp-status-chip[data-status='REJECTED'] {
      color: var(--cp-color-status-rejected-text);
      background: var(--cp-color-status-rejected-bg);
      border-color: var(--cp-color-status-rejected-border);
    }
  `,
})
export class CpStatusChipComponent {
  readonly status = input.required<ComplaintStatus>();
  readonly size = input<'md' | 'lg'>('md');

  readonly icon = computed(() => STATUS_ICONS[this.status()]);
  readonly labelKey = computed(() => `status.chip.${this.status()}`);
}
