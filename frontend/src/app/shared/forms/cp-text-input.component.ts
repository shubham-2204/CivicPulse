import {
  ChangeDetectionStrategy,
  Component,
  forwardRef,
  input,
  signal,
} from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { CpIconButtonComponent } from '../actions/cp-icon-button.component';

@Component({
  selector: 'cp-text-input',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CpIconButtonComponent],
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => CpTextInputComponent),
      multi: true,
    },
  ],
  template: `
    <div class="cp-text-input" [class.cp-text-input--invalid]="invalid()">
      <input
        class="cp-text-input__control"
        [id]="controlId()"
        [attr.type]="effectiveType()"
        [attr.autocomplete]="autocomplete()"
        [attr.inputmode]="inputmode()"
        [attr.aria-invalid]="invalid() ? true : null"
        [attr.aria-describedby]="describedBy()"
        [disabled]="isDisabled()"
        [readonly]="readonly()"
        [value]="value()"
        (input)="onInput($event)"
        (blur)="onTouched()"
      />
      @if (showPasswordToggle() && type() === 'password') {
        <cp-icon-button
          class="cp-text-input__toggle"
          [icon]="reveal() ? 'eye-off' : 'eye'"
          [labelKey]="reveal() ? 'forms.hidePassword' : 'forms.showPassword'"
          (click)="reveal.set(!reveal())"
        />
      }
    </div>
  `,
  styles: `
    .cp-text-input {
      position: relative;
      display: flex;
      align-items: center;
      width: 100%;
    }
    .cp-text-input__control {
      width: 100%;
      min-height: var(--cp-touch-target);
      padding: 0 var(--cp-space-3);
      border: var(--cp-border-width-1) solid var(--cp-color-border-control);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-bg-surface);
      color: var(--cp-color-text-primary);
      font: inherit;
    }
    .cp-text-input__control:focus-visible {
      outline: var(--cp-border-width-focus) solid var(--cp-color-focus-ring);
      outline-offset: var(--cp-focus-offset);
      border-color: var(--cp-color-primary);
    }
    .cp-text-input--invalid .cp-text-input__control {
      border-width: var(--cp-border-width-2);
      border-color: var(--cp-color-error-fg);
    }
    .cp-text-input__control:disabled {
      background: var(--cp-color-bg-disabled);
      color: var(--cp-color-text-disabled);
    }
    .cp-text-input__control:read-only {
      background: var(--cp-color-bg-sunken);
    }
    .cp-text-input__toggle {
      position: absolute;
      inset-inline-end: var(--cp-space-1);
    }
  `,
})
export class CpTextInputComponent implements ControlValueAccessor {
  readonly controlId = input.required<string>();
  readonly type = input<'text' | 'email' | 'password' | 'date' | 'tel'>('text');
  readonly autocomplete = input('off');
  readonly inputmode = input<string | null>(null);
  readonly describedBy = input<string | null>(null);
  readonly invalid = input(false);
  readonly readonly = input(false);
  readonly showPasswordToggle = input(false);

  readonly value = signal('');
  readonly reveal = signal(false);
  readonly isDisabled = signal(false);

  private onChange: (value: string) => void = () => undefined;
  onTouched: () => void = () => undefined;

  effectiveType(): string {
    if (this.type() === 'password' && this.reveal()) {
      return 'text';
    }
    return this.type();
  }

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

  onInput(event: Event): void {
    const next = (event.target as HTMLInputElement).value;
    this.value.set(next);
    this.onChange(next);
  }
}
