import { ChangeDetectionStrategy, Component } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { CpIconComponent } from '../icons/cp-icon.component';

/** Shown only when the parent includes it (server overdue flag; BR-SLA-07). */
@Component({
  selector: 'cp-overdue-badge',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CpIconComponent, TranslocoPipe],
  template: `
    <span class="cp-overdue-badge">
      <cp-icon name="overdue" size="sm" />
      <span>{{ 'status.OVERDUE' | transloco }}</span>
    </span>
  `,
  styles: `
    .cp-overdue-badge {
      display: inline-flex;
      align-items: center;
      gap: var(--cp-space-1h);
      min-height: var(--cp-chip-height);
      padding: 0 var(--cp-space-2);
      border-radius: var(--cp-radius-pill);
      border: var(--cp-border-width-1) solid var(--cp-color-status-overdue-border);
      background: var(--cp-color-status-overdue-bg);
      color: var(--cp-color-status-overdue-text);
      font-size: var(--cp-font-size-label);
      font-weight: var(--cp-font-weight-semibold);
    }
  `,
})
export class CpOverdueBadgeComponent {}
