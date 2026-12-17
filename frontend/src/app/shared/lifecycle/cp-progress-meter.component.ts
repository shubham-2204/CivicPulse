import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import type { ComplaintStatus } from '../labels/cp-status-chip.component';

export type ProgressPercent = 0 | 25 | 50 | 85 | 100;

@Component({
  selector: 'cp-progress-meter',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe],
  template: `
    <div class="cp-progress">
      <div
        class="cp-progress__bar"
        role="progressbar"
        [attr.aria-valuemin]="0"
        [attr.aria-valuemax]="100"
        [attr.aria-valuenow]="percent()"
        [attr.aria-valuetext]="valueText()"
        [attr.data-status]="status()"
      >
        <span class="cp-progress__fill" aria-hidden="true" [style.width.%]="percent()"></span>
      </div>
      <span class="cp-progress__value">{{ percent() }}%</span>
    </div>
    @if (showExplanation()) {
      <p class="cp-progress__explain">{{ 'progress.explanation' | transloco }}</p>
    }
  `,
  styles: `
    .cp-progress {
      display: flex;
      align-items: center;
      gap: var(--cp-space-3);
    }
    .cp-progress__bar {
      flex: 1;
      height: 0.5rem;
      border-radius: var(--cp-radius-pill);
      background: var(--cp-color-bar-track);
      overflow: hidden;
    }
    .cp-progress__fill {
      display: block;
      height: 100%;
      background: var(--cp-color-primary);
    }
    .cp-progress__bar[data-status='REPORTED'] .cp-progress__fill {
      background: var(--cp-color-status-reported-border);
    }
    .cp-progress__bar[data-status='ASSIGNED'] .cp-progress__fill {
      background: var(--cp-color-status-assigned-border);
    }
    .cp-progress__bar[data-status='IN_PROGRESS'] .cp-progress__fill {
      background: var(--cp-color-status-in-progress-border);
    }
    .cp-progress__bar[data-status='RESOLVED'] .cp-progress__fill {
      background: var(--cp-color-status-resolved-border);
    }
    .cp-progress__bar[data-status='CLOSED'] .cp-progress__fill {
      background: var(--cp-color-status-closed-border);
    }
    .cp-progress__bar[data-status='REJECTED'] .cp-progress__fill {
      background: var(--cp-color-status-rejected-border);
    }
    .cp-progress__value {
      font-size: var(--cp-font-size-table-cell);
      font-variant-numeric: tabular-nums;
      min-width: 3rem;
      text-align: end;
    }
    .cp-progress__explain {
      margin: var(--cp-space-2) 0 0;
      font-size: var(--cp-font-size-caption);
      color: var(--cp-color-text-muted);
    }
  `,
})
export class CpProgressMeterComponent {
  readonly percent = input<ProgressPercent>(0);
  readonly status = input<ComplaintStatus | null>(null);
  readonly showExplanation = input(false);

  readonly valueText = computed(() => `Progress: ${this.percent()}%`);
}
