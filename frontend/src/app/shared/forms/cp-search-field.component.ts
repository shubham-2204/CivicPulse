import { ChangeDetectionStrategy, Component, forwardRef, input, signal } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { CpIconButtonComponent } from '../actions/cp-icon-button.component';
import { CpIconComponent } from '../icons/cp-icon.component';

@Component({
  selector: 'cp-search-field',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CpIconComponent, CpIconButtonComponent],
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => CpSearchFieldComponent),
      multi: true,
    },
  ],
  templateUrl: './cp-search-field.component.html',
  styleUrl: './cp-search-field.component.css',
})
export class CpSearchFieldComponent implements ControlValueAccessor {
  readonly controlId = input.required<string>();
  readonly visibleLabel = input.required<string>();
  readonly describedBy = input<string | null>(null);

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

  onInput(event: Event): void {
    const next = (event.target as HTMLInputElement).value;
    this.value.set(next);
    this.onChange(next);
  }

  clear(): void {
    this.value.set('');
    this.onChange('');
  }
}
