import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { catchError, finalize, map, of, switchMap } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import type { ComplaintListItem } from '../../core/contracts/complaints';
import { ApiProblemError } from '../../core/contracts/problem';
import { inlineErrorContext } from '../../core/interceptors/problem.interceptor';
import { TimeFormat } from '../../core/formatting/time-format';
import { CpPageHeaderComponent } from '../../shared/display/cp-page-header.component';
import { CpPaginationComponent } from '../../shared/display/cp-pagination.component';
import { CpEmptyStateComponent } from '../../shared/feedback/cp-empty-state.component';
import { CpLoadingIndicatorComponent } from '../../shared/feedback/cp-loading-indicator.component';
import { CpMessageBannerComponent } from '../../shared/feedback/cp-message-banner.component';
import { CpFilterBarComponent } from '../../shared/filters/cp-filter-bar.component';
import type { CpSelectOption } from '../../shared/forms/cp-select.component';
import { CpOverdueBadgeComponent } from '../../shared/labels/cp-overdue-badge.component';
import { CpStatusChipComponent } from '../../shared/labels/cp-status-chip.component';
import { CpTagComponent } from '../../shared/labels/cp-tag.component';
import { officerWorkQueryParams, parseOfficerWorkQuery } from './pd01-officer-work-query';

const STATUS_KEYS = [
  'REPORTED',
  'ASSIGNED',
  'IN_PROGRESS',
  'RESOLVED',
  'CLOSED',
  'REJECTED',
] as const;

/** SCR-15 My work (IMP-145). PD-01 query syntax decided by OD-5 (AF-07). */
@Component({
  selector: 'cp-officer-work-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    TranslocoPipe,
    CpPageHeaderComponent,
    CpFilterBarComponent,
    CpPaginationComponent,
    CpStatusChipComponent,
    CpOverdueBadgeComponent,
    CpTagComponent,
    CpEmptyStateComponent,
    CpLoadingIndicatorComponent,
    CpMessageBannerComponent,
  ],
  template: `
    <section class="cp-officer-work">
      <cp-page-header titleKey="officerWork.title" descriptionKey="officerWork.description" />

      @if (errorKey(); as err) {
        <cp-message-banner tone="error" [bodyKey]="err" />
      }

      <cp-filter-bar
        [statusOptions]="statusOptions"
        [status]="status()"
        [query]="query()"
        (statusChange)="onStatus($event)"
        (searchSubmit)="onSearch($event)"
        (cleared)="onClear()"
      />

      @if (loading()) {
        <cp-loading-indicator />
      } @else if (items().length === 0) {
        <cp-empty-state messageKey="officerWork.empty" />
      } @else {
        <div class="cp-officer-work__table-wrap">
          <table class="cp-officer-work__table">
            <caption class="cp-officer-work__caption">
              {{
                'officerWork.caption' | transloco
              }}
            </caption>
            <thead>
              <tr>
                <th scope="col">{{ 'officerWork.colReference' | transloco }}</th>
                <th scope="col">{{ 'officerWork.colTitle' | transloco }}</th>
                <th scope="col">{{ 'officerWork.colCategory' | transloco }}</th>
                <th scope="col">{{ 'officerWork.colStatus' | transloco }}</th>
                <th scope="col">{{ 'officerWork.colDue' | transloco }}</th>
              </tr>
            </thead>
            <tbody>
              @for (item of items(); track item.id) {
                <tr>
                  <td>
                    <a [routerLink]="['/complaints', item.id]">{{ item.reference }}</a>
                  </td>
                  <td>
                    <a [routerLink]="['/complaints', item.id]">{{ item.title }}</a>
                    @if (item.anonymous) {
                      <cp-tag labelKey="tags.anonymous" />
                    }
                  </td>
                  <td>{{ 'catalogue.categories.' + item.category.code | transloco }}</td>
                  <td>
                    <cp-status-chip [status]="item.status" />
                    @if (item.overdue) {
                      <cp-overdue-badge />
                    }
                  </td>
                  <td>{{ format.formatDateTime(item.dueAt) }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>

        <ul class="cp-officer-work__stack">
          @for (item of items(); track item.id) {
            <li>
              <a class="cp-officer-work__card" [routerLink]="['/complaints', item.id]">
                <p class="cp-officer-work__ref">{{ item.reference }}</p>
                <h3>{{ item.title }}</h3>
                <p>{{ 'catalogue.categories.' + item.category.code | transloco }}</p>
                <cp-status-chip [status]="item.status" />
                @if (item.overdue) {
                  <cp-overdue-badge />
                }
                <p>{{ format.formatDateTime(item.dueAt) }}</p>
              </a>
            </li>
          }
        </ul>

        @if (totalPages() > 1) {
          <cp-pagination
            [page]="displayPage()"
            [totalPages]="totalPages()"
            (pageChange)="onPage($event)"
          />
        }
      }
    </section>
  `,
  styles: `
    .cp-officer-work {
      max-width: var(--cp-container-wide, 80rem);
      margin: 0 auto;
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-4);
    }
    .cp-officer-work__caption {
      position: absolute;
      width: 1px;
      height: 1px;
      overflow: hidden;
      clip: rect(0 0 0 0);
    }
    .cp-officer-work__table {
      width: 100%;
      border-collapse: collapse;
    }
    .cp-officer-work__table th,
    .cp-officer-work__table td {
      padding: var(--cp-space-3);
      border-bottom: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      text-align: start;
      font-size: var(--cp-font-size-table-cell);
    }
    .cp-officer-work__stack {
      display: none;
      list-style: none;
      margin: 0;
      padding: 0;
      gap: var(--cp-space-3);
    }
    .cp-officer-work__card {
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-2);
      padding: var(--cp-space-3);
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-md);
      color: inherit;
      text-decoration: none;
    }
    .cp-officer-work__ref {
      margin: 0;
      color: var(--cp-color-text-muted);
      font-size: var(--cp-font-size-caption);
    }
    @media (max-width: 39.99rem) {
      .cp-officer-work__table-wrap {
        display: none;
      }
      .cp-officer-work__stack {
        display: flex;
        flex-direction: column;
      }
    }
  `,
})
export class OfficerWorkPageComponent implements OnInit {
  private readonly api = inject(ApiClient);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  readonly format = inject(TimeFormat);

  readonly statusOptions: CpSelectOption[] = STATUS_KEYS.map((key) => ({
    value: key,
    labelKey: `status.${key}`,
  }));

  readonly status = signal('');
  readonly query = signal('');
  readonly page = signal(0);
  readonly loading = signal(true);
  readonly items = signal<ComplaintListItem[]>([]);
  readonly totalPages = signal(1);
  readonly errorKey = signal<string | null>(null);

  readonly displayPage = computed(() => this.page() + 1);

  private readonly destroyRef = inject(DestroyRef);
  private loadSeq = 0;

  ngOnInit(): void {
    this.route.queryParamMap
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        switchMap((params) => {
          const parsed = parseOfficerWorkQuery(params);
          this.status.set(parsed.status);
          this.query.set(parsed.q);
          this.page.set(parsed.page);
          return this.loadWork();
        }),
      )
      .subscribe();
  }

  onStatus(status: string): void {
    void this.writeQuery({
      status,
      q: this.query(),
      page: 0,
    });
  }

  onSearch(q: string): void {
    void this.writeQuery({
      status: this.status(),
      q,
      page: 0,
    });
  }

  onClear(): void {
    void this.writeQuery({ status: '', q: '', page: 0 });
  }

  onPage(displayPage: number): void {
    void this.writeQuery({
      status: this.status(),
      q: this.query(),
      page: Math.max(0, displayPage - 1),
    });
  }

  private async writeQuery(next: { status: string; q: string; page: number }): Promise<void> {
    await this.router.navigate(['/officer/work'], {
      queryParams: officerWorkQueryParams(next),
    });
  }

  private loadWork() {
    const seq = ++this.loadSeq;
    this.loading.set(true);
    this.errorKey.set(null);
    return this.api
      .listOfficerComplaints(
        {
          status: this.status() || null,
          q: this.query() || null,
          page: this.page(),
        },
        inlineErrorContext(),
      )
      .pipe(
        map((result) => {
          this.items.set([...result.items]);
          this.totalPages.set(Math.max(1, result.totalPages));
          return null;
        }),
        catchError((error: unknown) => {
          this.items.set([]);
          if (error instanceof ApiProblemError) {
            const code = error.problem.code;
            if (code === 'PAGE_INVALID' || code === 'STATUS_FILTER_INVALID') {
              this.errorKey.set(`errors.${code}`);
              return of(null);
            }
          }
          this.errorKey.set('officerWork.loadFailed');
          return of(null);
        }),
        finalize(() => {
          if (seq === this.loadSeq) {
            this.loading.set(false);
          }
        }),
      );
  }
}
