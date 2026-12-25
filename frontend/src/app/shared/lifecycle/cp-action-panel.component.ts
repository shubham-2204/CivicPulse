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
  templateUrl: './cp-action-panel.component.html',
  styleUrl: './cp-action-panel.component.css',
})
export class CpActionPanelComponent {
  readonly actionId = input.required<CpServerActionId>();
  readonly actions = input<string[]>([]);
  readonly titleKey = input.required<string>();
  readonly explanationKey = input<string | null>(null);

  readonly headingId = `cp-action-panel-${Math.random().toString(36).slice(2, 9)}`;

  readonly allowed = computed(() => this.actions().includes(this.actionId()));
}
