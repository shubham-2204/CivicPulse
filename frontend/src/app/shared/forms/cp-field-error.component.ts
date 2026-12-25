import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';

@Component({
  selector: 'cp-field-error',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe],
  template: `
    @if (messageKey()) {
      <p class="cp-field-error" role="alert">
        <span aria-hidden="true">!</span>
        {{ messageKey()! | transloco }}
      </p>
    }
  `,
  styles: `
    .cp-field-error {
      margin: var(--cp-space-1) 0 0;
      display: flex;
      gap: var(--cp-space-2);
      color: var(--cp-color-error-text);
      font-size: var(--cp-font-size-caption);
    }
  `,
})
export class CpFieldErrorComponent {
  readonly messageKey = input<string | null>(null);
}
