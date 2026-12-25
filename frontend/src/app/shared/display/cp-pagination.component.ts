import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { CpButtonComponent } from '../actions/cp-button.component';

@Component({
  selector: 'cp-pagination',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CpButtonComponent, TranslocoPipe],
  templateUrl: './cp-pagination.component.html',
  styleUrl: './cp-pagination.component.css',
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
