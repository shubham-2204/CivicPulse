import {
  ChangeDetectionStrategy,
  Component,
  forwardRef,
  input,
  signal,
} from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { TranslocoPipe } from '@jsverse/transloco';
import { CpIconComponent } from '../icons/cp-icon.component';

export interface CpSelectOption {
  value: string;
  labelKey: string;
}

@Component({
  selector: 'cp-select',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CpIconComponent, TranslocoPipe],
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => CpSelectComponent),
      multi: true,
    },
  ],
  template: `
    <div class="cp-select" [class.cp-select--invalid]="invalid()">
      <select
        class="cp-select__control"
        [id]="controlId()"
        [disabled]="isDisabled()"
        [attr.aria-invalid]="invalid() ? true : null"
        [attr.aria-describedby]="describedBy()"
        [value]="value()"
        (change)="onChangeEvent($event)"
        (blur)="onTouched()"
      >
        @if (placeholderKey()) {
          <option value="" disabled [selected]="!value()">
            {{ placeholderKey()! | transloco }}
          </option>
        }
        @for (option of options(); track option.value) {
          <option [value]="option.value" [selected]="option.value === value()">
            {{ option.labelKey | transloco }}
          </option>
        }
      </select>
      <cp-icon class="cp-select__chevron" name="chevron-down" size="sm" />
    </div>
    @if (isDisabled() && disabledReasonKey()) {
      <p class="cp-select__reason">{{ disabledReasonKey()! | transloco }}</p>
    }
  `,
  styles: `
    .cp-select {
      position: relative;
      width: 100%;
    }
    .cp-select__control {
      width: 100%;
      min-height: var(--cp-touch-target);
      padding: 0 calc(var(--cp-space-8) + var(--cp-space-2)) 0 var(--cp-space-3);
      border: var(--cp-border-width-1) solid var(--cp-color-border-control);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-bg-surface);
      color: var(--cp-color-text-primary);
      font: inherit;
      appearance: none;
    }
    .cp-select__control:focus-visible {
      outline: var(--cp-border-width-focus) solid var(--cp-color-focus-ring);
      outline-offset: var(--cp-focus-offset);
      border-color: var(--cp-color-primary);
    }
    .cp-select--invalid .cp-select__control {
      border-width: var(--cp-border-width-2);
      border-color: var(--cp-color-error-fg);
    }
    .cp-select__chevron {
      position: absolute;
      inset-inline-end: var(--cp-space-3);
      top: 50%;
      transform: translateY(-50%);
      pointer-events: none;
      color: var(--cp-color-text-muted);
    }
    .cp-select__reason {
      margin: var(--cp-space-1) 0 0;
      font-size: var(--cp-font-size-caption);
      color: var(--cp-color-text-muted);
    }
  `,
})
export class CpSelectComponent implements ControlValueAccessor {
  readonly controlId = input.required<string>();
  readonly options = input<CpSelectOption[]>([]);
  readonly placeholderKey = input<string | null>(null);
  readonly disabledReasonKey = input<string | null>(null);
  readonly describedBy = input<string | null>(null);
  readonly invalid = input(false);

  readonly value = signal('');
  readonly isDisabled = signal(false);

  private onChange: (value: string) => void = () => undefined;
  onTouched: () => void = () => undefined;

  writeValue(value: string | null): void {
    this.value.set(value ?? '');
  }

  registerOnChange(fn: (value: string) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.isDisabled.set(isDisabled);
  }

  onChangeEvent(event: Event): void {
    const next = (event.target as HTMLSelectElement).value;
    this.value.set(next);
    this.onChange(next);
  }
}
