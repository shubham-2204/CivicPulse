import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { CpIconComponent } from '../icons/cp-icon.component';
import type { CpIconName } from '../icons/icon-registry';

@Component({
  selector: 'cp-tag',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CpIconComponent, TranslocoPipe],
  template: `
    <span class="cp-tag">
      @if (icon(); as iconName) {
        <cp-icon [name]="iconName" size="sm" />
      }
      <span>{{ labelKey() | transloco }}</span>
    </span>
  `,
  styles: `
    .cp-tag {
      display: inline-flex;
      align-items: center;
      gap: var(--cp-space-1h);
      min-height: var(--cp-chip-height);
      padding: 0 var(--cp-space-2);
      border-radius: var(--cp-radius-pill);
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      background: var(--cp-color-secondary-subtle);
      color: var(--cp-color-secondary);
      font-size: var(--cp-font-size-label);
      font-weight: var(--cp-font-weight-semibold);
    }
  `,
})
export class CpTagComponent {
  readonly labelKey = input.required<string>();
  readonly icon = input<CpIconName | null>(null);
}
