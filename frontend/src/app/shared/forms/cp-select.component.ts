import { ChangeDetectionStrategy, Component, forwardRef, input, signal } from '@angular/core';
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
  templateUrl: './cp-select.component.html',
  styleUrl: './cp-select.component.css',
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
