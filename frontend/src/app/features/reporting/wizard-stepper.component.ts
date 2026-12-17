import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';

export type WizardStepId = 'service' | 'details' | 'location' | 'privacy';

const STEPS: { id: WizardStepId; labelKey: string }[] = [
  { id: 'service', labelKey: 'report.steps.service' },
  { id: 'details', labelKey: 'report.steps.details' },
  { id: 'location', labelKey: 'report.steps.location' },
  { id: 'privacy', labelKey: 'report.steps.privacy' },
];

/** C-29 four-step report indicator — markers are not links (AF-03 provisional). */
@Component({
  selector: 'cp-wizard-stepper',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe],
  template: `
    <nav class="cp-wizard-stepper" [attr.aria-label]="'report.stepperLabel' | transloco">
      <p class="cp-wizard-stepper__narrow">
        {{
          'report.stepStatus'
            | transloco
              : {
                  step: currentIndex() + 1,
                  total: 4,
                  name: (STEPS[currentIndex()].labelKey | transloco),
                }
        }}
      </p>
      <ol class="cp-wizard-stepper__list">
        @for (step of STEPS; track step.id; let i = $index) {
          <li
            class="cp-wizard-stepper__item"
            [attr.aria-current]="i === currentIndex() ? 'step' : null"
            [class.cp-wizard-stepper__item--current]="i === currentIndex()"
            [class.cp-wizard-stepper__item--done]="i < currentIndex()"
            [class.cp-wizard-stepper__item--error]="errorSteps().includes(step.id)"
          >
            <span class="cp-wizard-stepper__marker" aria-hidden="true">
              @if (i < currentIndex()) {
                ✓
              } @else {
                {{ i + 1 }}
              }
            </span>
            <span class="cp-wizard-stepper__label">{{ step.labelKey | transloco }}</span>
            @if (errorSteps().includes(step.id)) {
              <span class="cp-wizard-stepper__error">{{
                'report.needsAttention' | transloco
              }}</span>
            }
          </li>
        }
      </ol>
      <div class="cp-wizard-stepper__bar" aria-hidden="true">
        @for (step of STEPS; track step.id; let i = $index) {
          <span
            class="cp-wizard-stepper__seg"
            [class.cp-wizard-stepper__seg--active]="i <= currentIndex()"
          ></span>
        }
      </div>
    </nav>
  `,
  styles: `
    .cp-wizard-stepper {
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-3);
      margin-bottom: var(--cp-space-5);
    }
    .cp-wizard-stepper__narrow {
      margin: 0;
      font-size: var(--cp-font-size-caption);
      color: var(--cp-color-text-secondary);
    }
    .cp-wizard-stepper__list {
      display: none;
      list-style: none;
      margin: 0;
      padding: 0;
      gap: var(--cp-space-3);
    }
    .cp-wizard-stepper__item {
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-1);
      flex: 1;
    }
    .cp-wizard-stepper__marker {
      width: 2rem;
      height: 2rem;
      display: inline-flex;
      align-items: center;
      justify-content: center;
      border-radius: 50%;
      border: var(--cp-border-width-2) solid var(--cp-color-border-control);
      font-weight: var(--cp-font-weight-semibold);
    }
    .cp-wizard-stepper__item--current .cp-wizard-stepper__marker {
      border-color: var(--cp-color-primary);
      background: var(--cp-color-primary-subtle, var(--cp-color-bg-sunken));
      color: var(--cp-color-primary);
    }
    .cp-wizard-stepper__item--done .cp-wizard-stepper__marker {
      background: var(--cp-color-success-bg);
      border-color: var(--cp-color-success-border);
      color: var(--cp-color-success-text);
    }
    .cp-wizard-stepper__label {
      font-size: var(--cp-font-size-caption);
    }
    .cp-wizard-stepper__error {
      font-size: var(--cp-font-size-caption);
      color: var(--cp-color-error-text);
    }
    .cp-wizard-stepper__bar {
      display: grid;
      grid-template-columns: repeat(4, 1fr);
      gap: var(--cp-space-1);
    }
    .cp-wizard-stepper__seg {
      height: 0.35rem;
      border-radius: var(--cp-radius-pill);
      background: var(--cp-color-border-subtle);
    }
    .cp-wizard-stepper__seg--active {
      background: var(--cp-color-primary);
    }
    @media (min-width: 40rem) {
      .cp-wizard-stepper__narrow,
      .cp-wizard-stepper__bar {
        display: none;
      }
      .cp-wizard-stepper__list {
        display: flex;
      }
    }
  `,
})
export class WizardStepperComponent {
  readonly STEPS = STEPS;
  readonly currentIndex = input(0);
  readonly errorSteps = input<WizardStepId[]>([]);
}
