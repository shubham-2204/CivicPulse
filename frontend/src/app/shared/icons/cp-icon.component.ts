import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { CP_ICON_NODES, type CpIconName } from './icon-registry';

export type CpIconSize = 'sm' | 'md' | 'lg' | 'xl' | 'tile';

@Component({
  selector: 'cp-icon',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './cp-icon.component.html',
  styleUrl: './cp-icon.component.css',
})
export class CpIconComponent {
  readonly name = input.required<CpIconName>();
  readonly size = input<CpIconSize>('md');

  readonly pixelSize = computed(() => {
    switch (this.size()) {
      case 'sm':
        return 16;
      case 'lg':
        return 24;
      case 'xl':
        return 32;
      case 'tile':
        return 40;
      default:
        return 20;
    }
  });

  readonly remSize = computed(() => {
    switch (this.size()) {
      case 'sm':
        return '1rem';
      case 'lg':
        return '1.5rem';
      case 'xl':
        return '2rem';
      case 'tile':
        return 'var(--cp-icon-tile, 2.5rem)';
      default:
        return '1.25rem';
    }
  });

  readonly nodes = computed(() => CP_ICON_NODES[this.name()] ?? []);
}
