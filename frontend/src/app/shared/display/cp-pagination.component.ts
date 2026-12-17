import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { CpButtonComponent } from '../actions/cp-button.component';

@Component({
  selector: 'cp-pagination',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CpButtonComponent, TranslocoPipe],
  template: `
    <nav class="cp-pagination" [attr.aria-label]="'common.pagination' | transloco">
      <cp-button
        variant="secondary"
        icon="chevron-left"
        [disabled]="page() <= 1"
        [disabledReasonKey]="page() <= 1 ? 'common.firstPage' : null"
        (click)="go(page() - 1)"
      >
        {{ 'common.previous' | transloco }}
      </cp-button>
      <p class="cp-pagination__status">
        {{ 'common.pageStatus' | transloco: { page: page(), total: totalPages() } }}
      </p>
      <cp-button
        variant="secondary"
        icon="chevron-right"
        [disabled]="page() >= totalPages()"
        [disabledReasonKey]="page() >= totalPages() ? 'common.lastPage' : null"
        (click)="go(page() + 1)"
      >
        {{ 'common.next' | transloco }}
      </cp-button>
    </nav>
  `,
  styles: `
    .cp-pagination {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: center;
      gap: var(--cp-target-gap);
    }
    .cp-pagination__status {
      margin: 0;
      min-width: 8rem;
      text-align: center;
      font-size: var(--cp-font-size-body-sm);
    }
  `,
})
export class CpPaginationComponent {
  readonly page = input(1);
  readonly totalPages = input(1);
  readonly pageChange = output<number>();

  go(next: number): void {
    if (next < 1 || next > this.totalPages() || next === this.page()) {
      return;
    }
    this.pageChange.emit(next);
  }
}
