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
  templateUrl: './officer-work-page.component.html',
  styleUrl: './officer-work-page.component.css',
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
