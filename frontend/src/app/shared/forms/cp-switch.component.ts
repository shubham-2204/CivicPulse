import { ChangeDetectionStrategy, Component, forwardRef, input, signal } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { TranslocoPipe } from '@jsverse/transloco';

@Component({
  selector: 'cp-switch',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe],
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => CpSwitchComponent),
      multi: true,
    },
  ],
  template: `
    <button
      type="button"
      class="cp-switch"
      role="switch"
      [id]="controlId()"
      [attr.aria-checked]="checked()"
      [attr.aria-describedby]="describedBy()"
      [disabled]="isDisabled()"
      (click)="toggle()"
    >
      <span class="cp-switch__track" aria-hidden="true">
        <span class="cp-switch__thumb"></span>
      </span>
      <span class="cp-switch__label">
        {{ labelKey() | transloco }}:
        {{ (checked() ? 'forms.switchOn' : 'forms.switchOff') | transloco }}
      </span>
    </button>
  `,
  styles: `
    .cp-switch {
      display: inline-flex;
      align-items: center;
      gap: var(--cp-space-3);
      min-height: var(--cp-touch-target);
      min-width: var(--cp-touch-target);
      padding: 0;
      border: none;
      background: transparent;
      color: var(--cp-color-text-primary);
      font: inherit;
      cursor: pointer;
      text-align: start;
    }
    .cp-switch:focus-visible {
      outline: var(--cp-border-width-focus) solid var(--cp-color-focus-ring);
      outline-offset: var(--cp-focus-offset);
    }
    .cp-switch__track {
      position: relative;
      width: 2.75rem;
      height: 1.5rem;
      border-radius: var(--cp-radius-pill);
      border: var(--cp-border-width-2) solid var(--cp-color-border-control);
      background: var(--cp-color-bg-sunken);
      flex-shrink: 0;
    }
    .cp-switch[aria-checked='true'] .cp-switch__track {
      background: var(--cp-color-primary);
      border-color: var(--cp-color-primary);
    }
    .cp-switch__thumb {
      position: absolute;
      top: 0.125rem;
      inset-inline-start: 0.125rem;
      width: 1rem;
      height: 1rem;
      border-radius: 50%;
      background: var(--cp-color-bg-surface);
      transition: inset-inline-start 120ms ease;
    }
    .cp-switch[aria-checked='true'] .cp-switch__thumb {
      inset-inline-start: 1.35rem;
    }
  `,
})
export class CpSwitchComponent implements ControlValueAccessor {
  readonly controlId = input.required<string>();
  readonly labelKey = input.required<string>();
  readonly describedBy = input<string | null>(null);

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

  toggle(): void {
    if (this.isDisabled()) {
      return;
    }
    const next = !this.checked();
    this.checked.set(next);
    this.onChange(next);
    this.onTouched();
  }
}
