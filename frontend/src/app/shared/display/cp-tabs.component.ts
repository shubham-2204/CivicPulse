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
  templateUrl: './cp-tabs.component.html',
  styleUrl: './cp-tabs.component.css',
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
