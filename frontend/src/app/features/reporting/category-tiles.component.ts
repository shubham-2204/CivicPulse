import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import type { CatalogueCategory, CatalogueDepartment } from '../../core/contracts/catalogue';

/** C-30 category choice tiles (IMP-123). */
@Component({
  selector: 'cp-category-tiles',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe],
  template: `
    <div
      class="cp-tile-grid"
      role="radiogroup"
      [attr.aria-label]="'report.serviceGroup' | transloco"
    >
      @for (category of categories(); track category.id) {
        <button
          type="button"
          class="cp-category-tile"
          role="radio"
          [attr.aria-checked]="selectedId() === category.id"
          [class.cp-category-tile--selected]="selectedId() === category.id"
          (click)="categorySelect.emit(category.id)"
        >
          <span class="cp-category-tile__icon" aria-hidden="true">{{
            iconGlyph(category.iconCode)
          }}</span>
          <span class="cp-category-tile__name">{{
            'catalogue.categories.' + category.code | transloco
          }}</span>
          <span class="cp-category-tile__dept">{{ departmentName(category.departmentId) }}</span>
          <span class="cp-category-tile__hours">
            {{ 'report.targetHours' | transloco: { hours: category.targetHours } }}
          </span>
          @if (selectedId() === category.id) {
            <span class="cp-category-tile__check" aria-hidden="true">✓</span>
          }
        </button>
      }
    </div>
  `,
  styles: `
    .cp-category-tile {
      position: relative;
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-1);
      align-items: flex-start;
      min-height: var(--cp-touch-target);
      padding: var(--cp-space-4);
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-bg-surface);
      color: inherit;
      font: inherit;
      text-align: start;
      cursor: pointer;
    }
    .cp-category-tile--selected {
      border-width: var(--cp-border-width-2);
      border-color: var(--cp-color-primary);
      background: var(--cp-color-primary-subtle, var(--cp-color-bg-sunken));
    }
    .cp-category-tile:focus-visible {
      outline: var(--cp-border-width-focus) solid var(--cp-color-focus-ring);
      outline-offset: var(--cp-focus-offset);
    }
    .cp-category-tile__icon {
      font-size: 1.5rem;
      line-height: 1;
    }
    .cp-category-tile__name {
      font-weight: var(--cp-font-weight-semibold);
    }
    .cp-category-tile__dept,
    .cp-category-tile__hours {
      font-size: var(--cp-font-size-caption);
      color: var(--cp-color-text-secondary);
    }
    .cp-category-tile__check {
      position: absolute;
      top: var(--cp-space-2);
      inset-inline-end: var(--cp-space-2);
      color: var(--cp-color-primary);
      font-weight: var(--cp-font-weight-semibold);
    }
  `,
})
export class CategoryTilesComponent {
  readonly categories = input.required<CatalogueCategory[]>();
  readonly departments = input.required<CatalogueDepartment[]>();
  readonly selectedId = input<number | null>(null);
  readonly categorySelect = output<number>();

  departmentName(departmentId: number): string {
    return this.departments().find((d) => d.id === departmentId)?.name ?? '';
  }

  iconGlyph(iconCode: string): string {
    return iconCode?.trim() ? iconCode.slice(0, 2).toUpperCase() : '··';
  }
}
