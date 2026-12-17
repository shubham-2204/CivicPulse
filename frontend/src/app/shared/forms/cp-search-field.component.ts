import {
  ChangeDetectionStrategy,
  Component,
  forwardRef,
  input,
  signal,
} from '@angular/core';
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
  template: `
    <div class="cp-search">
      <cp-icon class="cp-search__leading" name="search" size="sm" />
      <input
        class="cp-search__control"
        type="search"
        [id]="controlId()"
        [attr.aria-label]="visibleLabel()"
        [attr.aria-describedby]="describedBy()"
        [disabled]="isDisabled()"
        [value]="value()"
        (input)="onInput($event)"
        (blur)="onTouched()"
      />
      @if (value()) {
        <cp-icon-button
          class="cp-search__clear"
          icon="clear"
          labelKey="forms.clearSearch"
          (click)="clear()"
        />
      }
    </div>
  `,
  styles: `
    .cp-search {
      position: relative;
      display: flex;
      align-items: center;
      width: 100%;
    }
    .cp-search__leading {
      position: absolute;
      inset-inline-start: var(--cp-space-3);
      color: var(--cp-color-text-muted);
      pointer-events: none;
    }
    .cp-search__control {
      width: 100%;
      min-height: var(--cp-touch-target);
      padding: 0 var(--cp-space-10) 0 var(--cp-space-8);
      border: var(--cp-border-width-1) solid var(--cp-color-border-control);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-bg-surface);
      color: var(--cp-color-text-primary);
      font: inherit;
    }
    .cp-search__control:focus-visible {
      outline: var(--cp-border-width-focus) solid var(--cp-color-focus-ring);
      outline-offset: var(--cp-focus-offset);
      border-color: var(--cp-color-primary);
    }
    .cp-search__clear {
      position: absolute;
      inset-inline-end: var(--cp-space-1);
    }
  `,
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
