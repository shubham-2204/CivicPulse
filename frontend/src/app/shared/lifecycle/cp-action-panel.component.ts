import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';

export type CpServerActionId =
  | 'assign'
  | 'reassign'
  | 'reject'
  | 'start'
  | 'progress'
  | 'resolve'
  | 'confirm'
  | 'reopen'
  | 'delete';

/** Framework shell: renders only when the server actions array includes actionId. */
@Component({
  selector: 'cp-action-panel',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe],
  template: `
    @if (allowed()) {
      <section class="cp-action-panel" [attr.aria-labelledby]="headingId">
        <h3 class="cp-action-panel__title" [id]="headingId">{{ titleKey() | transloco }}</h3>
        @if (explanationKey()) {
          <p class="cp-action-panel__explain">{{ explanationKey()! | transloco }}</p>
        }
        <div class="cp-action-panel__fields"><ng-content /></div>
        <div class="cp-action-panel__actions"><ng-content select="[panelActions]" /></div>
      </section>
    }
  `,
  styles: `
    .cp-action-panel {
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-3);
      padding: var(--cp-space-4);
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-bg-surface);
    }
    .cp-action-panel__title {
      margin: 0;
      font-size: var(--cp-font-size-h3);
    }
    .cp-action-panel__explain {
      margin: 0;
      color: var(--cp-color-text-secondary);
      font-size: var(--cp-font-size-body-sm);
    }
    .cp-action-panel__actions {
      display: flex;
      flex-wrap: wrap;
      gap: var(--cp-space-3);
      justify-content: flex-end;
    }
  `,
})
export class CpActionPanelComponent {
  readonly actionId = input.required<CpServerActionId>();
  readonly actions = input<string[]>([]);
  readonly titleKey = input.required<string>();
  readonly explanationKey = input<string | null>(null);

  readonly headingId = `cp-action-panel-${Math.random().toString(36).slice(2, 9)}`;

  readonly allowed = computed(() => this.actions().includes(this.actionId()));
}
