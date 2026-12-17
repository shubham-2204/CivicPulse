import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { CpIconComponent } from '../icons/cp-icon.component';
import type { CpIconName } from '../icons/icon-registry';

@Component({
  selector: 'cp-empty-state',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CpIconComponent, TranslocoPipe, RouterLink],
  template: `
    <div class="cp-empty">
      @if (icon(); as iconName) {
        <cp-icon class="cp-empty__icon" [name]="iconName" size="lg" />
      }
      <p class="cp-empty__message">{{ messageKey() | transloco }}</p>
      @if (actionLabelKey() && routerLink()) {
        <a class="cp-empty__action" [routerLink]="routerLink()">{{
          actionLabelKey()! | transloco
        }}</a>
      } @else if (actionLabelKey() && href()) {
        <a class="cp-empty__action" [attr.href]="href()">{{ actionLabelKey()! | transloco }}</a>
      }
      <ng-content select="[emptyAction]" />
    </div>
  `,
  styles: `
    .cp-empty {
      display: flex;
      flex-direction: column;
      align-items: flex-start;
      gap: var(--cp-space-3);
      padding-block: var(--cp-space-8);
      max-width: 40rem;
    }
    .cp-empty__icon {
      color: var(--cp-color-text-muted);
    }
    .cp-empty__message {
      margin: 0;
      color: var(--cp-color-text-secondary);
    }
    .cp-empty__action {
      color: var(--cp-color-text-link);
      text-decoration: underline;
      min-height: var(--cp-touch-target);
      display: inline-flex;
      align-items: center;
    }
  `,
})
export class CpEmptyStateComponent {
  readonly icon = input<CpIconName | null>('info');
  readonly messageKey = input.required<string>();
  readonly actionLabelKey = input<string | null>(null);
  readonly href = input<string | null>(null);
  readonly routerLink = input<string | unknown[] | null>(null);
}
