import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { TimeFormat } from '../../core/formatting/time-format';
import { CpStatusChipComponent, type ComplaintStatus } from '../labels/cp-status-chip.component';

export interface CpTimelineEvent {
  code: string;
  status?: ComplaintStatus | null;
  note?: string | null;
  actorDisplayName?: string | null;
  occurredAt: string;
}

@Component({
  selector: 'cp-timeline',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe, CpStatusChipComponent],
  templateUrl: './cp-timeline.component.html',
  styleUrl: './cp-timeline.component.css',
})
export class CpTimelineComponent {
  readonly format = inject(TimeFormat);

  readonly variant = input<'full' | 'public'>('full');
  readonly events = input<CpTimelineEvent[]>([]);

  readonly visibleEvents = computed(() => {
    const events = this.events();
    if (this.variant() === 'public') {
      return events.filter((event) => event.code !== 'DELETED' && event.code !== 'RESTORED');
    }
    return events;
  });
}
