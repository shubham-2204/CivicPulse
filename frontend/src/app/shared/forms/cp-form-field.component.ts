import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';

@Component({
  selector: 'cp-form-field',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe],
  template: `
    <div class="cp-form-field" [class.cp-form-field--error]="!!errorKey() || !!errorText()">
      <label class="cp-form-field__label" [attr.for]="controlId()">
        {{ labelKey() | transloco }}
        @if (required()) {
          <span class="cp-form-field__required">{{ 'forms.required' | transloco }}</span>
        }
      </label>
      <div class="cp-form-field__control">
        <ng-content />
      </div>
      @if (hintKey() || counterText()) {
        <div class="cp-form-field__meta" [id]="hintId()">
          @if (hintKey()) {
            <span class="cp-form-field__hint">{{ hintKey()! | transloco }}</span>
          }
          @if (counterText()) {
            <span class="cp-form-field__counter" aria-live="polite">{{ counterText() }}</span>
          }
        </div>
      }
      @if (errorText() || errorKey()) {
        <p class="cp-form-field__error" [id]="errorId()" role="alert">
          <span aria-hidden="true">!</span>
          @if (errorText()) {
            {{ errorText() }}
          } @else {
            {{ errorKey()! | transloco }}
          }
        </p>
      }
    </div>
  `,
  styles: `
    .cp-form-field {
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-1h);
      width: 100%;
    }
    .cp-form-field__label {
      font-size: var(--cp-font-size-label);
      font-weight: var(--cp-font-weight-semibold);
      color: var(--cp-color-text-primary);
    }
    .cp-form-field__required {
      font-weight: var(--cp-font-weight-regular);
      color: var(--cp-color-text-muted);
    }
    .cp-form-field__meta {
      display: flex;
      justify-content: space-between;
      gap: var(--cp-space-3);
      font-size: var(--cp-font-size-caption);
      color: var(--cp-color-text-muted);
    }
    .cp-form-field__error {
      margin: 0;
      display: flex;
      gap: var(--cp-space-2);
      color: var(--cp-color-error-text);
      font-size: var(--cp-font-size-caption);
    }
  `,
})
export class CpFormFieldComponent {
  readonly labelKey = input.required<string>();
  readonly controlId = input.required<string>();
  readonly required = input(false);
  readonly hintKey = input<string | null>(null);
  readonly errorKey = input<string | null>(null);
  readonly errorText = input<string | null>(null);
  readonly counterText = input<string | null>(null);

  readonly hintId = computed(() => `${this.controlId()}-hint`);
  readonly errorId = computed(() => `${this.controlId()}-error`);

  describedBy(): string | null {
    const parts: string[] = [];
    if (this.hintKey() || this.counterText()) {
      parts.push(this.hintId());
    }
    if (this.errorText() || this.errorKey()) {
      parts.push(this.errorId());
    }
    return parts.length ? parts.join(' ') : null;
  }
}
