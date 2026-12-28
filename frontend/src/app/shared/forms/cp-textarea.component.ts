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
  templateUrl: './cp-textarea.component.html',
  styleUrl: './cp-textarea.component.css',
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
