import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import type { SimilarComplaintItem } from '../../core/contracts/complaints';
import { CpButtonComponent } from '../../shared/actions/cp-button.component';
import { CpPriorityChipComponent } from '../../shared/labels/cp-priority-chip.component';
import { CpStatusChipComponent } from '../../shared/labels/cp-status-chip.component';

/** C-48 duplicate suggestion cards (IMP-124). */
@Component({
  selector: 'cp-duplicate-suggestions',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe, CpButtonComponent, CpStatusChipComponent, CpPriorityChipComponent],
  templateUrl: './duplicate-suggestions.component.html',
  styleUrl: './duplicate-suggestions.component.css',
})
export class DuplicateSuggestionsComponent {
  readonly items = input<SimilarComplaintItem[]>([]);
  readonly linkedId = input<number | null>(null);
  readonly link = output<number>();
  readonly unlink = output<void>();

  /** Display only: the API keeps full precision and decides canLink from the raw distance. */
  wholeMetres(value: number): number {
    return Math.round(value);
  }
}
