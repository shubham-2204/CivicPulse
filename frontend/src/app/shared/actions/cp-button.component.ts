import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { CpIconComponent } from '../icons/cp-icon.component';
import type { CpIconName } from '../icons/icon-registry';

export type CpButtonVariant = 'primary' | 'secondary' | 'tertiary' | 'danger';
export type CpButtonSize = 'md' | 'sm';

@Component({
  selector: 'cp-button',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CpIconComponent, TranslocoPipe],
  template: `
    <button
      class="cp-button"
      [class.cp-button--primary]="variant() === 'primary'"
      [class.cp-button--secondary]="variant() === 'secondary'"
      [class.cp-button--tertiary]="variant() === 'tertiary'"
      [class.cp-button--danger]="variant() === 'danger'"
      [class.cp-button--sm]="size() === 'sm'"
      [attr.type]="type()"
      [disabled]="disabled() || busy()"
      [attr.aria-busy]="busy() ? true : null"
      [attr.aria-describedby]="disabledReasonId()"
      [attr.aria-label]="ariaLabel()"
    >
      @if (busy()) {
        <cp-icon name="spinner" size="sm" />
        <span>{{ 'common.sending' | transloco }}</span>
      } @else {
        @if (icon(); as iconName) {
          <cp-icon [name]="iconName" size="sm" />
        }
        <span class="cp-button__label"><ng-content /></span>
      }
    </button>
    @if (disabled() && disabledReasonKey()) {
      <span class="cp-button__reason" [id]="disabledReasonId()">{{
        disabledReasonKey()! | transloco
      }}</span>
    }
  `,
  styles: `
    :host {
      display: inline-flex;
      flex-direction: column;
      align-items: flex-start;
      gap: var(--cp-space-1);
      max-width: 100%;
    }
    .cp-button {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      gap: var(--cp-space-2);
      min-height: var(--cp-control-height-md);
      min-width: var(--cp-touch-target);
      max-width: 100%;
      padding: var(--cp-space-1h, 0.375rem) var(--cp-space-4);
      border-radius: var(--cp-radius-md);
      border: var(--cp-border-width-1) solid transparent;
      font: inherit;
      font-size: var(--cp-font-size-button);
      font-weight: var(--cp-font-weight-semibold);
      line-height: var(--cp-line-height-button);
      white-space: normal;
      text-align: center;
      cursor: pointer;
    }
    .cp-button:focus-visible {
      outline: var(--cp-border-width-focus) solid var(--cp-color-focus-ring);
      outline-offset: var(--cp-focus-offset);
    }
    .cp-button:disabled {
      cursor: not-allowed;
      opacity: 1;
      color: var(--cp-color-text-disabled);
      background: var(--cp-color-bg-disabled);
      border-color: var(--cp-color-border-disabled);
    }
    .cp-button--sm {
      min-height: var(--cp-touch-target);
      padding: var(--cp-space-1) var(--cp-space-3);
      font-size: var(--cp-font-size-body-sm);
    }
    @media (min-width: 1024px) {
      .cp-button--sm {
        min-height: var(--cp-control-height-sm);
      }
    }
    .cp-button--primary:not(:disabled) {
      background: var(--cp-color-primary);
      color: var(--cp-color-text-on-primary);
    }
    .cp-button--primary:not(:disabled):hover {
      background: var(--cp-color-primary-hover);
    }
    .cp-button--primary:not(:disabled):active {
      background: var(--cp-color-primary-active);
    }
    .cp-button--secondary:not(:disabled) {
      background: transparent;
      color: var(--cp-color-secondary);
      border-color: var(--cp-color-secondary);
    }
    .cp-button--secondary:not(:disabled):hover {
      background: var(--cp-color-secondary-subtle);
    }
    .cp-button--tertiary:not(:disabled) {
      background: transparent;
      color: var(--cp-color-primary);
      text-decoration: none;
    }
    .cp-button--tertiary:not(:disabled):hover {
      background: var(--cp-color-primary-subtle);
      text-decoration: underline;
    }
    .cp-button--danger:not(:disabled) {
      background: var(--cp-color-error-fg);
      color: var(--cp-color-text-on-danger);
    }
    .cp-button__reason {
      font-size: var(--cp-font-size-caption);
      color: var(--cp-color-text-muted);
    }
  `,
})
export class CpButtonComponent {
  readonly variant = input<CpButtonVariant>('primary');
  readonly size = input<CpButtonSize>('md');
  readonly type = input<'button' | 'submit' | 'reset'>('button');
  readonly disabled = input(false);
  readonly busy = input(false);
  readonly icon = input<CpIconName | null>(null);
  readonly disabledReasonKey = input<string | null>(null);
  readonly disabledReasonId = input('cp-button-reason');
  readonly ariaLabel = input<string | null>(null);
}
