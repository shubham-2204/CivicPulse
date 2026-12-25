import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';

@Component({
  selector: 'cp-radio',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe],
  template: `
    <label class="cp-radio" [attr.for]="controlId()">
      <input
        class="cp-radio__input"
        type="radio"
        [id]="controlId()"
        [name]="name()"
        [value]="value()"
        [checked]="checked()"
        [disabled]="disabled()"
        (change)="onSelect()"
      />
      <span class="cp-radio__label">{{ labelKey() | transloco }}</span>
    </label>
  `,
  styles: `
    .cp-radio {
      display: inline-flex;
      align-items: center;
      gap: var(--cp-space-2);
      min-height: var(--cp-touch-target);
      cursor: pointer;
    }
    .cp-radio__input {
      width: 1.5rem;
      height: 1.5rem;
      accent-color: var(--cp-color-primary);
    }
  `,
})
export class CpRadioComponent {
  readonly controlId = input.required<string>();
  readonly name = input.required<string>();
  readonly value = input.required<string>();
  readonly labelKey = input.required<string>();
  readonly checked = input(false);
  readonly disabled = input(false);
  readonly selected = input<(value: string) => void>(() => undefined);

  onSelect(): void {
    this.selected()(this.value());
  }
}
