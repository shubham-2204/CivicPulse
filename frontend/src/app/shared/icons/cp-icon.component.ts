import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { CP_ICON_NODES, type CpIconName } from './icon-registry';

@Component({
  selector: 'cp-icon',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <svg
      class="cp-icon"
      [attr.width]="pixelSize()"
      [attr.height]="pixelSize()"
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
    }
    .cp-icon {
      display: block;
    }
  `,
})
export class CpIconComponent {
  readonly name = input.required<CpIconName>();
  readonly size = input<'sm' | 'md' | 'lg'>('md');

  readonly pixelSize = computed(() => {
    switch (this.size()) {
      case 'sm':
        return 16;
      case 'lg':
        return 24;
      default:
        return 20;
    }
  });

  readonly nodes = computed(() => CP_ICON_NODES[this.name()] ?? []);
}
