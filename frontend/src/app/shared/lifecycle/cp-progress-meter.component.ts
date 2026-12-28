import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import type { ComplaintStatus } from '../labels/cp-status-chip.component';

export type ProgressPercent = 0 | 25 | 50 | 85 | 100;

@Component({
  selector: 'cp-progress-meter',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe],
  templateUrl: './cp-progress-meter.component.html',
  styleUrl: './cp-progress-meter.component.css',
})
export class CpProgressMeterComponent {
  readonly percent = input<ProgressPercent>(0);
  readonly status = input<ComplaintStatus | null>(null);
  readonly showExplanation = input(false);

  readonly valueText = computed(() => `Progress: ${this.percent()}%`);
}
