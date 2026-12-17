import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { CpIconComponent } from '../icons/cp-icon.component';

/** DA-07 recommended treatment while AF-05 remains open. */
@Component({
  selector: 'cp-loading-indicator',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CpIconComponent, TranslocoPipe],
  template: `
    <div class="cp-loading" role="status">
      <cp-icon class="cp-loading__spinner" name="spinner" size="lg" />
      <span>{{ labelKey() | transloco }}</span>
    </div>
  `,
  styles: `
    .cp-loading {
      display: inline-flex;
      align-items: center;
      gap: var(--cp-space-3);
      min-height: 8rem;
      color: var(--cp-color-text-secondary);
    }
    .cp-loading__spinner {
      width: 1.5rem;
      height: 1.5rem;
    }
    @media (prefers-reduced-motion: no-preference) {
      .cp-loading__spinner {
        animation: cp-spin 0.9s linear infinite;
      }
    }
    @keyframes cp-spin {
      to {
        transform: rotate(360deg);
      }
    }
  `,
})
export class CpLoadingIndicatorComponent {
  readonly labelKey = input('common.loading');
}
