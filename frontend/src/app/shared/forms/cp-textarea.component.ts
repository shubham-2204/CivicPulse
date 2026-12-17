import {
  ChangeDetectionStrategy,
  Component,
  computed,
  forwardRef,
  input,
  signal,
} from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { utf16Length } from './utf16-length';

@Component({
  selector: 'cp-textarea',
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => CpTextareaComponent),
      multi: true,
    },
  ],
  template: `
    <textarea
      class="cp-textarea"
      [class.cp-textarea--invalid]="invalid()"
      [id]="controlId()"
      [attr.aria-invalid]="invalid() ? true : null"
      [attr.aria-describedby]="describedBy()"
      [disabled]="isDisabled()"
      [value]="value()"
      (input)="onInput($event)"
      (blur)="onTouched()"
    ></textarea>
  `,
  styles: `
    .cp-textarea {
      width: 100%;
      min-height: 7rem;
      max-height: 16rem;
      padding: var(--cp-space-3);
      border: var(--cp-border-width-1) solid var(--cp-color-border-control);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-bg-surface);
      color: var(--cp-color-text-primary);
      font: inherit;
      resize: vertical;
    }
    .cp-textarea:focus-visible {
      outline: var(--cp-border-width-focus) solid var(--cp-color-focus-ring);
      outline-offset: var(--cp-focus-offset);
      border-color: var(--cp-color-primary);
    }
    .cp-textarea--invalid {
      border-width: var(--cp-border-width-2);
      border-color: var(--cp-color-error-fg);
    }
  `,
})
export class CpTextareaComponent implements ControlValueAccessor {
  readonly controlId = input.required<string>();
  readonly maxLength = input<number | null>(null);
  readonly describedBy = input<string | null>(null);
  readonly invalid = input(false);

  readonly value = signal('');
  readonly isDisabled = signal(false);

  readonly counterText = computed(() => {
    const max = this.maxLength();
    if (max == null) {
      return null;
    }
    return `${utf16Length(this.value())} / ${max}`;
  });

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

  onInput(event: Event): void {
    const next = (event.target as HTMLTextAreaElement).value;
    this.value.set(next);
    this.onChange(next);
  }
}
