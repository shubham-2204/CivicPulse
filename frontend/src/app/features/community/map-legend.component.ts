import { ChangeDetectionStrategy, Component } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';

/** C-37 map legend (IMP-157). Glyphs match community markers. */
@Component({
  selector: 'cp-map-legend',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe],
  template: `
    <ul class="cp-map-legend" [attr.aria-label]="'community.legend.label' | transloco">
      <li>
        <span class="cp-map-legend__glyph" data-tone="high" aria-hidden="true">|||</span>
        {{ 'community.legend.high' | transloco }}
      </li>
      <li>
        <span class="cp-map-legend__glyph" data-tone="medium" aria-hidden="true">||</span>
        {{ 'community.legend.medium' | transloco }}
      </li>
      <li>
        <span class="cp-map-legend__glyph" data-tone="low" aria-hidden="true">|</span>
        {{ 'community.legend.low' | transloco }}
      </li>
      <li>
        <span class="cp-map-legend__glyph" data-tone="closed" aria-hidden="true">✓</span>
        {{ 'community.legend.closed' | transloco }}
      </li>
    </ul>
  `,
  styles: `
    .cp-map-legend {
      list-style: none;
      margin: 0;
      padding: var(--cp-space-3);
      display: flex;
      flex-wrap: wrap;
      gap: var(--cp-space-3);
      background: var(--cp-color-bg-surface);
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-md);
    }
    .cp-map-legend li {
      display: flex;
      align-items: center;
      gap: var(--cp-space-2);
    }
    .cp-map-legend__glyph {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: 1.5rem;
      height: 1.5rem;
      border-radius: 50% 50% 50% 0;
      transform: rotate(-45deg);
      color: #fff;
      font-size: 0.65rem;
      font-weight: 700;
    }
    .cp-map-legend__glyph[data-tone='high'] {
      background: var(--cp-color-priority-high);
    }
    .cp-map-legend__glyph[data-tone='medium'] {
      background: var(--cp-color-priority-medium);
    }
    .cp-map-legend__glyph[data-tone='low'] {
      background: var(--cp-color-priority-low);
    }
    .cp-map-legend__glyph[data-tone='closed'] {
      background: var(--cp-color-priority-closed);
    }
  `,
})
export class MapLegendComponent {}
