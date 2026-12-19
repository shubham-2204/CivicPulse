import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { CP_ICON_NODES, type CpIconName } from './icon-registry';

export type CpIconSize = 'sm' | 'md' | 'lg' | 'xl' | 'tile';

@Component({
  selector: 'cp-icon',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <svg
      class="cp-icon"
      [attr.width]="pixelSize()"
      [attr.height]="pixelSize()"
      [style.width]="remSize()"
      [style.height]="remSize()"
      viewBox="0 0 24 24"
      aria-hidden="true"
      focusable="false"
    >
      @for (node of nodes(); track $index) {
        @switch (node.tag) {
          @case ('path') {
            <path
              [attr.d]="node.attrs['d']"
              [attr.fill]="node.attrs['fill']"
              [attr.stroke]="node.attrs['stroke']"
              [attr.stroke-width]="node.attrs['stroke-width']"
              [attr.stroke-linecap]="node.attrs['stroke-linecap']"
              [attr.stroke-linejoin]="node.attrs['stroke-linejoin']"
              [attr.opacity]="node.attrs['opacity']"
            />
          }
          @case ('circle') {
            <circle
              [attr.cx]="node.attrs['cx']"
              [attr.cy]="node.attrs['cy']"
              [attr.r]="node.attrs['r']"
              [attr.fill]="node.attrs['fill']"
              [attr.stroke]="node.attrs['stroke']"
              [attr.stroke-width]="node.attrs['stroke-width']"
              [attr.opacity]="node.attrs['opacity']"
            />
          }
          @case ('rect') {
            <rect
              [attr.x]="node.attrs['x']"
              [attr.y]="node.attrs['y']"
              [attr.width]="node.attrs['width']"
              [attr.height]="node.attrs['height']"
              [attr.rx]="node.attrs['rx']"
              [attr.fill]="node.attrs['fill']"
              [attr.stroke]="node.attrs['stroke']"
              [attr.stroke-width]="node.attrs['stroke-width']"
            />
          }
        }
      }
    </svg>
  `,
  styles: `
    :host {
      display: inline-flex;
      line-height: 0;
      color: inherit;
      flex-shrink: 0;
    }
    .cp-icon {
      display: block;
    }
  `,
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
