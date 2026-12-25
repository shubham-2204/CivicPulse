import { ChangeDetectionStrategy, Component, forwardRef, input, signal } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { TranslocoPipe } from '@jsverse/transloco';

@Component({
  selector: 'cp-checkbox',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe],
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => CpCheckboxComponent),
      multi: true,
    },
  ],
  template: `
    <label class="cp-checkbox" [attr.for]="controlId()">
      <input
        class="cp-checkbox__input"
        type="checkbox"
        [id]="controlId()"
        [checked]="checked()"
        [disabled]="isDisabled()"
        (change)="onToggle($event)"
        (blur)="onTouched()"
      />
      <span class="cp-checkbox__label">{{ labelKey() | transloco }}</span>
    </label>
  `,
  styles: `
    .cp-checkbox {
      display: inline-flex;
      align-items: center;
      gap: var(--cp-space-2);
      min-height: var(--cp-touch-target);
      cursor: pointer;
    }
    .cp-checkbox__input {
      width: 1.5rem;
      height: 1.5rem;
      accent-color: var(--cp-color-primary);
    }
  `,
})
export class CpCheckboxComponent implements ControlValueAccessor {
  readonly controlId = input.required<string>();
  readonly labelKey = input.required<string>();

  readonly checked = signal(false);
  readonly isDisabled = signal(false);

  private onChange: (value: boolean) => void = () => undefined;
  onTouched: () => void = () => undefined;

  writeValue(value: boolean | null): void {
    this.checked.set(!!value);
  }

  registerOnChange(fn: (value: boolean) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.isDisabled.set(isDisabled);
  }

  onToggle(event: Event): void {
    const next = (event.target as HTMLInputElement).checked;
    this.checked.set(next);
    this.onChange(next);
  }
}
