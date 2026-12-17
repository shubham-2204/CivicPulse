import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { CpIconComponent } from '../icons/cp-icon.component';
import type { CpIconName } from '../icons/icon-registry';

@Component({
  selector: 'cp-icon-button',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CpIconComponent, TranslocoPipe],
  template: `
    <button
      type="button"
      class="cp-icon-button"
      [class.cp-icon-button--filled]="variant() === 'filled'"
      [class.cp-icon-button--pressed]="pressed() === true"
      [disabled]="disabled()"
      [attr.aria-label]="labelKey() | transloco"
      [attr.aria-pressed]="pressed() === null ? null : pressed()"
    >
      <cp-icon [name]="icon()" />
    </button>
  `,
  styles: `
    .cp-icon-button {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: var(--cp-touch-target);
      height: var(--cp-touch-target);
      padding: 0;
      border: none;
      border-radius: var(--cp-radius-md);
      background: transparent;
      color: var(--cp-color-text-primary);
      cursor: pointer;
    }
    .cp-icon-button:focus-visible {
      outline: var(--cp-border-width-focus) solid var(--cp-color-focus-ring);
      outline-offset: var(--cp-focus-offset);
    }
    .cp-icon-button:disabled {
      color: var(--cp-color-text-disabled);
      cursor: not-allowed;
    }
    .cp-icon-button--filled {
      background: var(--cp-color-bg-raised);
    }
    .cp-icon-button--pressed {
      background: var(--cp-color-primary-subtle);
      color: var(--cp-color-primary);
    }
  `,
})
export class CpIconButtonComponent {
  readonly icon = input.required<CpIconName>();
  readonly labelKey = input.required<string>();
  readonly variant = input<'ghost' | 'filled'>('ghost');
  readonly pressed = input<boolean | null>(null);
  readonly disabled = input(false);
}
