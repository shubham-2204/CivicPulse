import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  inject,
  input,
  output,
} from '@angular/core';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import type { CatalogueCategory, CatalogueDepartment } from '../../core/contracts/catalogue';
import {
  resolveCategoryIconName,
  type CpCategoryIconName,
} from '../../shared/icons/category-icons';
import { CpIconComponent } from '../../shared/icons/cp-icon.component';

/** C-30 category choice tiles (IMP-123, G-09). */
@Component({
  selector: 'cp-category-tiles',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe, CpIconComponent],
  template: `
    <div
      class="cp-tile-grid"
      role="radiogroup"
      [attr.aria-label]="'report.serviceGroup' | transloco"
    >
      @for (category of categories(); track category.id; let i = $index) {
        <button
          type="button"
          class="cp-category-tile"
          role="radio"
          [attr.aria-checked]="selectedId() === category.id"
          [attr.tabindex]="isTabStop(i, category.id) ? 0 : -1"
          [attr.data-category-code]="category.code"
          [attr.data-category-icon]="categoryIcon(category)"
          [class.cp-category-tile--selected]="selectedId() === category.id"
          (click)="categorySelect.emit(category.id)"
          (keydown)="onKeydown($event, i)"
        >
          <span class="cp-category-tile__icon" aria-hidden="true">
            <cp-icon [name]="categoryIcon(category)" size="tile" />
          </span>
          <span class="cp-category-tile__name">{{
            'catalogue.categories.' + category.code | transloco
          }}</span>
          <span class="cp-category-tile__dept">{{ departmentName(category.departmentId) }}</span>
          <span class="cp-category-tile__hours">
            {{ 'report.targetHours' | transloco: { hours: category.targetHours } }}
          </span>
          @if (selectedId() === category.id) {
            <span class="cp-category-tile__check" aria-hidden="true">
              <cp-icon name="check" size="sm" />
            </span>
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
      gap: var(--cp-space-1h, 0.375rem);
      align-items: flex-start;
      min-height: var(--cp-touch-target);
      min-width: 0;
      padding: var(--cp-space-4);
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-bg-surface);
      color: inherit;
      font: inherit;
      text-align: start;
      cursor: pointer;
      overflow-wrap: anywhere;
    }
    .cp-category-tile:hover {
      border-color: var(--cp-color-border-control);
      background: var(--cp-color-bg-row-hover);
    }
    .cp-category-tile--selected,
    .cp-category-tile--selected:hover {
      border-width: var(--cp-border-width-2);
      border-color: var(--cp-color-primary);
      background: var(--cp-color-primary-subtle, var(--cp-color-bg-sunken));
    }
    .cp-category-tile:focus-visible {
      outline: var(--cp-border-width-focus) solid var(--cp-color-focus-ring);
      outline-offset: var(--cp-focus-offset);
    }
    .cp-category-tile__icon {
      display: inline-flex;
      color: var(--cp-color-primary);
      line-height: 0;
      margin-bottom: var(--cp-space-1);
    }
    .cp-category-tile__name {
      font-weight: var(--cp-font-weight-semibold);
      padding-inline-end: var(--cp-space-5);
    }
    .cp-category-tile__dept,
    .cp-category-tile__hours {
      font-size: var(--cp-font-size-caption);
      color: var(--cp-color-text-secondary);
    }
    .cp-category-tile__check {
      position: absolute;
      top: var(--cp-space-3);
      inset-inline-end: var(--cp-space-3);
      display: inline-flex;
      color: var(--cp-color-primary);
    }
  `,
})
export class CategoryTilesComponent {
  private readonly transloco = inject(TranslocoService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  readonly categories = input.required<CatalogueCategory[]>();
  readonly departments = input.required<CatalogueDepartment[]>();
  readonly selectedId = input<number | null>(null);
  readonly categorySelect = output<number>();

  departmentName(departmentId: number): string {
    const department = this.departments().find((d) => d.id === departmentId);
    return department ? this.transloco.translate(`catalogue.departments.${department.code}`) : '';
  }

  categoryIcon(category: Pick<CatalogueCategory, 'code' | 'iconCode'>): CpCategoryIconName {
    return resolveCategoryIconName(category);
  }

  isTabStop(index: number, categoryId: number): boolean {
    const selected = this.selectedId();
    const list = this.categories();
    if (selected !== null && list.some((item) => item.id === selected)) {
      return categoryId === selected;
    }
    return index === 0;
  }

  onKeydown(event: KeyboardEvent, index: number): void {
    const list = this.categories();
    if (list.length === 0) {
      return;
    }
    let nextIndex = index;
    switch (event.key) {
      case 'ArrowRight':
      case 'ArrowDown':
        nextIndex = (index + 1) % list.length;
        break;
      case 'ArrowLeft':
      case 'ArrowUp':
        nextIndex = (index - 1 + list.length) % list.length;
        break;
      case 'Home':
        nextIndex = 0;
        break;
      case 'End':
        nextIndex = list.length - 1;
        break;
      case ' ':
      case 'Enter':
        event.preventDefault();
        this.categorySelect.emit(list[index]!.id);
        return;
      default:
        return;
    }
    event.preventDefault();
    const target = list[nextIndex]!;
    this.categorySelect.emit(target.id);
    queueMicrotask(() => {
      const buttons =
        this.host.nativeElement.querySelectorAll<HTMLButtonElement>('button.cp-category-tile');
      buttons[nextIndex]?.focus();
    });
  }
}
