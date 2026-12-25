import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';

export type WizardStepId = 'service' | 'details' | 'location' | 'privacy';

const STEPS: { id: WizardStepId; labelKey: string }[] = [
  { id: 'service', labelKey: 'report.steps.service' },
  { id: 'details', labelKey: 'report.steps.details' },
  { id: 'location', labelKey: 'report.steps.location' },
  { id: 'privacy', labelKey: 'report.steps.privacy' },
];

/** Four-step report indicator — markers are not links. */
@Component({
  selector: 'cp-wizard-stepper',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe],
  templateUrl: './wizard-stepper.component.html',
  styleUrl: './wizard-stepper.component.css',
})
export class WizardStepperComponent {
  readonly STEPS = STEPS;
  readonly currentIndex = input(0);
  readonly errorSteps = input<WizardStepId[]>([]);
}
