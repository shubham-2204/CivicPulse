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
  template: `
    <ol class="cp-timeline">
      @for (event of visibleEvents(); track $index) {
        <li class="cp-timeline__item" [attr.data-status]="event.status ?? null">
          <span class="cp-timeline__marker" aria-hidden="true"></span>
          <div class="cp-timeline__content">
            <h4 class="cp-timeline__label">{{ 'timeline.' + event.code | transloco }}</h4>
            @if (event.status) {
              <cp-status-chip [status]="event.status" />
            }
            @if (variant() === 'full' && event.note) {
              <p class="cp-timeline__note">{{ event.note }}</p>
            }
            @if (variant() === 'full' && event.actorDisplayName) {
              <p class="cp-timeline__actor">{{ event.actorDisplayName }}</p>
            }
            <time class="cp-timeline__time" [attr.datetime]="event.occurredAt">
              {{ format.formatDateTime(event.occurredAt) }}
            </time>
          </div>
        </li>
      }
    </ol>
  `,
  styles: `
    .cp-timeline {
      list-style: none;
      margin: 0;
      padding: 0;
      border-inline-start: 2px solid var(--cp-color-border-subtle);
    }
    .cp-timeline__item {
      position: relative;
      padding-inline-start: var(--cp-space-5);
      padding-bottom: var(--cp-space-5);
    }
    .cp-timeline__marker {
      position: absolute;
      inset-inline-start: -0.55rem;
      top: 0.2rem;
      width: 1rem;
      height: 1rem;
      border-radius: 50%;
      background: var(--cp-color-border-control);
      border: 2px solid var(--cp-color-bg-surface);
    }
    .cp-timeline__item[data-status='REPORTED'] .cp-timeline__marker {
      background: var(--cp-color-status-reported-border);
    }
    .cp-timeline__item[data-status='ASSIGNED'] .cp-timeline__marker {
      background: var(--cp-color-status-assigned-border);
    }
    .cp-timeline__item[data-status='IN_PROGRESS'] .cp-timeline__marker {
      background: var(--cp-color-status-in-progress-border);
    }
    .cp-timeline__item[data-status='RESOLVED'] .cp-timeline__marker {
      background: var(--cp-color-status-resolved-border);
    }
    .cp-timeline__item[data-status='CLOSED'] .cp-timeline__marker {
      background: var(--cp-color-status-closed-border);
    }
    .cp-timeline__item[data-status='REJECTED'] .cp-timeline__marker {
      background: var(--cp-color-status-rejected-border);
    }
    .cp-timeline__label {
      margin: 0 0 var(--cp-space-2);
      font-size: var(--cp-font-size-h4);
    }
    .cp-timeline__note {
      margin: var(--cp-space-2) 0;
      white-space: pre-wrap;
      overflow-wrap: anywhere;
    }
    .cp-timeline__actor,
    .cp-timeline__time {
      margin: var(--cp-space-1) 0 0;
      color: var(--cp-color-text-muted);
      font-size: var(--cp-font-size-caption);
    }
  `,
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
