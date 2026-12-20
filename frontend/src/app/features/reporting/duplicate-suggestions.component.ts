import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import type { SimilarComplaintItem } from '../../core/contracts/complaints';
import { CpButtonComponent } from '../../shared/actions/cp-button.component';
import {
  CpPriorityChipComponent,
  type ComplaintPriority,
} from '../../shared/labels/cp-priority-chip.component';
import {
  CpStatusChipComponent,
  type ComplaintStatus,
} from '../../shared/labels/cp-status-chip.component';

/** C-48 duplicate suggestion cards (IMP-124). */
@Component({
  selector: 'cp-duplicate-suggestions',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe, CpButtonComponent, CpStatusChipComponent, CpPriorityChipComponent],
  template: `
    @if (items().length) {
      <section class="cp-dup" [attr.aria-label]="'report.duplicatesLabel' | transloco">
        <h2>{{ 'report.duplicatesTitle' | transloco }}</h2>
        <ul class="cp-dup__list">
          @for (item of items(); track item.id) {
            <li class="cp-dup__card" [class.cp-dup__card--linked]="linkedId() === item.id">
              <div class="cp-dup__head">
                <strong>{{ item.title }}</strong>
                <span class="cp-dup__ref">{{ item.reference }}</span>
              </div>
              <p class="cp-dup__address">{{ item.address }}</p>
              <div class="cp-dup__meta">
                <cp-status-chip [status]="asStatus(item.status)" />
                <cp-priority-chip [priority]="asPriority(item.priority)" />
                <span>{{
                  'report.distanceMeters' | transloco: { meters: wholeMetres(item.distanceMeters) }
                }}</span>
                <span>{{ 'report.supporters' | transloco: { count: item.supporterCount } }}</span>
              </div>
              @if (linkedId() === item.id) {
                <div class="cp-dup__linked">
                  <span>{{ 'report.linked' | transloco }}</span>
                  <cp-button variant="tertiary" size="sm" type="button" (click)="unlink.emit()">
                    {{ 'report.removeLink' | transloco }}
                  </cp-button>
                </div>
              } @else if (item.canLink) {
                <cp-button variant="secondary" size="sm" type="button" (click)="link.emit(item.id)">
                  {{ 'report.sameIssue' | transloco }}
                </cp-button>
              }
            </li>
          }
        </ul>
      </section>
    }
  `,
  styles: `
    .cp-dup h2 {
      margin: 0 0 var(--cp-space-3);
      font-size: var(--cp-font-size-h3);
    }
    .cp-dup__list {
      list-style: none;
      margin: 0;
      padding: 0;
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-3);
    }
    .cp-dup__card {
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-2);
      padding: var(--cp-space-4);
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-bg-surface);
    }
    .cp-dup__card--linked {
      border-width: var(--cp-border-width-2);
      border-color: var(--cp-color-primary);
    }
    .cp-dup__head {
      display: flex;
      flex-wrap: wrap;
      justify-content: space-between;
      gap: var(--cp-space-2);
    }
    .cp-dup__ref {
      font-family: var(--cp-font-family-mono, ui-monospace, monospace);
      font-size: var(--cp-font-size-caption);
    }
    .cp-dup__address,
    .cp-dup__meta {
      margin: 0;
      display: flex;
      flex-wrap: wrap;
      gap: var(--cp-space-2);
      align-items: center;
      color: var(--cp-color-text-secondary);
      font-size: var(--cp-font-size-caption);
    }
    .cp-dup__linked {
      display: flex;
      align-items: center;
      gap: var(--cp-space-3);
      color: var(--cp-color-primary);
      font-weight: var(--cp-font-weight-semibold);
    }
  `,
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

  asStatus(value: string): ComplaintStatus {
    return value as ComplaintStatus;
  }

  asPriority(value: string): ComplaintPriority {
    return value as ComplaintPriority;
  }
}
