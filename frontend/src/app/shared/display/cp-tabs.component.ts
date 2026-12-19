import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';

export interface CpTabItem {
  id: string;
  labelKey: string;
}

@Component({
  selector: 'cp-tabs',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe],
  template: `
    <div class="cp-tabs">
      <div class="cp-tabs__list" role="tablist" tabindex="0" (keydown)="onKeydown($event)">
        @for (tab of tabs(); track tab.id; let i = $index) {
          <button
            type="button"
            class="cp-tabs__tab"
            role="tab"
            [id]="tabId(tab.id)"
            [attr.aria-selected]="tab.id === activeId()"
            [attr.aria-controls]="panelId(tab.id)"
            [attr.tabindex]="tab.id === activeId() ? 0 : -1"
            (click)="select(tab.id)"
          >
            {{ tab.labelKey | transloco }}
          </button>
        }
      </div>
      <div
        class="cp-tabs__panel"
        role="tabpanel"
        [id]="panelId(activeId())"
        [attr.aria-labelledby]="tabId(activeId())"
      >
        <ng-content />
      </div>
    </div>
  `,
  styles: `
    .cp-tabs__list {
      display: flex;
      flex-wrap: wrap;
      gap: var(--cp-space-2);
      border-bottom: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
    }
    .cp-tabs__tab {
      min-height: var(--cp-touch-target);
      min-width: var(--cp-touch-target);
      padding: var(--cp-space-1) var(--cp-space-3);
      border: none;
      border-bottom: 3px solid transparent;
      background: transparent;
      color: var(--cp-color-text-secondary);
      font: inherit;
      line-height: var(--cp-line-height-button);
      cursor: pointer;
    }
    .cp-tabs__tab[aria-selected='true'] {
      color: var(--cp-color-text-primary);
      font-weight: var(--cp-font-weight-semibold);
      border-bottom-color: var(--cp-color-primary);
    }
    .cp-tabs__tab:focus-visible {
      outline: var(--cp-border-width-focus) solid var(--cp-color-focus-ring);
      outline-offset: var(--cp-focus-offset);
    }
    .cp-tabs__panel {
      padding-top: var(--cp-space-4);
    }
  `,
})
export class CpTabsComponent {
  readonly tabs = input<CpTabItem[]>([]);
  readonly activeId = input.required<string>();
  readonly activeIdChange = output<string>();

  tabId(id: string): string {
    return `cp-tab-${id}`;
  }

  panelId(id: string): string {
    return `cp-tabpanel-${id}`;
  }

  select(id: string): void {
    if (id !== this.activeId()) {
      this.activeIdChange.emit(id);
    }
  }

  onKeydown(event: KeyboardEvent): void {
    const list = this.tabs();
    if (list.length === 0) {
      return;
    }
    const index = list.findIndex((tab) => tab.id === this.activeId());
    let next = index;
    switch (event.key) {
      case 'ArrowRight':
        next = (index + 1) % list.length;
        break;
      case 'ArrowLeft':
        next = (index - 1 + list.length) % list.length;
        break;
      case 'Home':
        next = 0;
        break;
      case 'End':
        next = list.length - 1;
        break;
      default:
        return;
    }
    event.preventDefault();
    this.select(list[next]!.id);
    queueMicrotask(() => document.getElementById(this.tabId(list[next]!.id))?.focus());
  }
}
