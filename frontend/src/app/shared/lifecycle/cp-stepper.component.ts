import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { CpIconComponent } from '../icons/cp-icon.component';
import type { ComplaintStatus } from '../labels/cp-status-chip.component';

type StageState = 'completed' | 'current' | 'notReached' | 'rejected';

interface StageView {
  key: string;
  state: StageState;
}

@Component({
  selector: 'cp-stepper',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe, CpIconComponent],
  template: `
    <ol class="cp-stepper" [attr.aria-label]="'stepper.label' | transloco">
      @for (stage of stages(); track stage.key; let i = $index) {
        <li
          class="cp-stepper__item"
          [attr.data-state]="stage.state"
          [attr.aria-current]="stage.state === 'current' ? 'step' : null"
        >
          <span class="cp-stepper__marker" aria-hidden="true">
            @if (stage.state === 'completed') {
              <cp-icon name="check" size="sm" />
            } @else if (stage.state === 'rejected') {
              <cp-icon name="close" size="sm" />
            } @else {
              {{ i + 1 }}
            }
          </span>
          <span class="cp-stepper__label">
            {{ stage.key | transloco }}
            <span class="cp-visually-hidden">{{ ('stepper.state.' + stage.state) | transloco }}</span>
          </span>
        </li>
      }
    </ol>
  `,
  styles: `
    :host {
      display: block;
      container-type: inline-size;
    }
    .cp-stepper {
      list-style: none;
      margin: 0;
      padding: 0;
      display: flex;
      gap: var(--cp-space-2);
    }
    .cp-stepper__item {
      flex: 1;
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: var(--cp-space-2);
      text-align: center;
    }
    .cp-stepper__marker {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: 2rem;
      height: 2rem;
      border-radius: 50%;
      border: 2px solid var(--cp-color-border-control);
      background: var(--cp-color-bg-surface);
      font-size: var(--cp-font-size-caption);
      font-weight: var(--cp-font-weight-semibold);
    }
    .cp-stepper__item[data-state='completed'] .cp-stepper__marker {
      background: var(--cp-color-text-primary);
      border-color: var(--cp-color-text-primary);
      color: var(--cp-color-text-on-primary);
    }
    .cp-stepper__item[data-state='current'] .cp-stepper__marker {
      border-color: var(--cp-color-primary);
      color: var(--cp-color-primary);
    }
    .cp-stepper__item[data-state='rejected'] .cp-stepper__marker {
      background: var(--cp-color-status-rejected-bg);
      border-color: var(--cp-color-status-rejected-border);
      color: var(--cp-color-status-rejected-text);
    }
    .cp-stepper__item[data-state='current'] .cp-stepper__label {
      font-weight: var(--cp-font-weight-semibold);
    }
    .cp-stepper__item[data-state='notReached'] .cp-stepper__label {
      color: var(--cp-color-text-muted);
    }
    .cp-visually-hidden {
      position: absolute;
      width: 1px;
      height: 1px;
      overflow: hidden;
      clip: rect(0 0 0 0);
    }
    @container (max-width: 39.99rem) {
      .cp-stepper {
        flex-direction: column;
        align-items: stretch;
      }
      .cp-stepper__item {
        flex-direction: row;
        justify-content: flex-start;
        text-align: start;
      }
    }
    @media (max-width: 39.99rem) {
      .cp-stepper {
        flex-direction: column;
        align-items: stretch;
      }
      .cp-stepper__item {
        flex-direction: row;
        justify-content: flex-start;
        text-align: start;
      }
    }
  `,
})
export class CpStepperComponent {
  readonly status = input.required<ComplaintStatus>();

  readonly stages = computed((): StageView[] => {
    const status = this.status();
    if (status === 'REJECTED') {
      return [
        { key: 'stepper.stage.rejected', state: 'rejected' },
        { key: 'stepper.stage.assigned', state: 'notReached' },
        { key: 'stepper.stage.inProgress', state: 'notReached' },
        { key: 'stepper.stage.repairDone', state: 'notReached' },
        { key: 'stepper.stage.verifiedClosed', state: 'notReached' },
      ];
    }

    const currentIndex = (() => {
      switch (status) {
        case 'REPORTED':
          return 0;
        case 'ASSIGNED':
          return 1;
        case 'IN_PROGRESS':
          return 2;
        case 'RESOLVED':
          return 3;
        case 'CLOSED':
          return 4;
        default:
          return 0;
      }
    })();

    const keys = [
      'stepper.stage.submitted',
      'stepper.stage.assigned',
      'stepper.stage.inProgress',
      'stepper.stage.repairDone',
      'stepper.stage.verifiedClosed',
    ];

    return keys.map((key, index) => {
      let state: StageState = 'notReached';
      if (status === 'CLOSED') {
        state = 'completed';
      } else if (index < currentIndex) {
        state = 'completed';
      } else if (index === currentIndex) {
        state = 'current';
      }
      return { key, state };
    });
  });
}
