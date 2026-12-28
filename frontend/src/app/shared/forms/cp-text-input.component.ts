import { ChangeDetectionStrategy, Component, forwardRef, input, signal } from '@angular/core';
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
  templateUrl: './cp-text-input.component.html',
  styleUrl: './cp-text-input.component.css',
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
