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
  templateUrl: './cp-stepper.component.html',
  styleUrl: './cp-stepper.component.css',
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
