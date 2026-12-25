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
  templateUrl: './category-tiles.component.html',
  styleUrl: './category-tiles.component.css',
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
