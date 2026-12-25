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
import { catchError, finalize, firstValueFrom, map, of, switchMap } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import type {
  ComplaintListItem,
  DeletedComplaintListItem,
  StatusCounts,
} from '../../core/contracts/complaints';
import { ApiProblemError } from '../../core/contracts/problem';
import { downloadComplaintsCsv } from '../../core/api/csv-download';
import {
  inlineErrorContext,
  navigateUnhandledProblem,
} from '../../core/interceptors/problem.interceptor';
import { TimeFormat } from '../../core/formatting/time-format';
import { CpPageHeaderComponent } from '../../shared/display/cp-page-header.component';
import { CpButtonComponent } from '../../shared/actions/cp-button.component';
import { CpCardComponent } from '../../shared/display/cp-card.component';
import { CpKpiTileComponent } from '../../shared/display/cp-kpi-tile.component';
import { CpPaginationComponent } from '../../shared/display/cp-pagination.component';
import { CpTabsComponent, type CpTabItem } from '../../shared/display/cp-tabs.component';
import { CpEmptyStateComponent } from '../../shared/feedback/cp-empty-state.component';
import { CpLoadingIndicatorComponent } from '../../shared/feedback/cp-loading-indicator.component';
import { CpMessageBannerComponent } from '../../shared/feedback/cp-message-banner.component';
import { CpFilterBarComponent } from '../../shared/filters/cp-filter-bar.component';
import type { CpSelectOption } from '../../shared/forms/cp-select.component';
import { CpOverdueBadgeComponent } from '../../shared/labels/cp-overdue-badge.component';
import { CpStatusChipComponent } from '../../shared/labels/cp-status-chip.component';
import { CpTagComponent } from '../../shared/labels/cp-tag.component';
import { myReportsQueryParams, parseMyReportsQuery, type MyReportsTab } from './my-reports-query';

const STATUS_KEYS: (keyof StatusCounts)[] = [
  'REPORTED',
  'ASSIGNED',
  'IN_PROGRESS',
  'RESOLVED',
  'CLOSED',
  'REJECTED',
];

/** SCR-07 My reports (IMP-126). PD-01 query syntax decided by OD-5 (AF-07). */
@Component({
  selector: 'cp-my-reports-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    TranslocoPipe,
    CpPageHeaderComponent,
    CpTabsComponent,
    CpFilterBarComponent,
    CpKpiTileComponent,
    CpPaginationComponent,
    CpCardComponent,
    CpStatusChipComponent,
    CpOverdueBadgeComponent,
    CpTagComponent,
    CpEmptyStateComponent,
    CpLoadingIndicatorComponent,
    CpMessageBannerComponent,
    CpButtonComponent,
  ],
  templateUrl: './my-reports-page.component.html',
  styleUrl: './my-reports-page.component.css',
})
export class MyReportsPageComponent implements OnInit {
  private readonly api = inject(ApiClient);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  readonly format = inject(TimeFormat);

  readonly tabs: CpTabItem[] = [
    { id: 'active', labelKey: 'tabs.active' },
    { id: 'deleted', labelKey: 'tabs.deleted' },
  ];

  readonly statusKeys = STATUS_KEYS;
  readonly statusOptions: CpSelectOption[] = STATUS_KEYS.map((key) => ({
    value: key,
    labelKey: `status.${key}`,
  }));

  readonly tab = signal<MyReportsTab>('active');
  readonly status = signal('');
  readonly query = signal('');
  readonly page = signal(0);
  readonly loading = signal(true);
  readonly activeItems = signal<ComplaintListItem[]>([]);
  readonly deletedItems = signal<DeletedComplaintListItem[]>([]);
  readonly counts = signal<StatusCounts | null>(null);
  readonly totalPages = signal(1);
  readonly errorKey = signal<string | null>(null);
  readonly noticeKey = signal<string | null>(null);
  readonly restoringId = signal<number | null>(null);
  readonly exporting = signal(false);
  readonly exportError = signal<string | null>(null);

  readonly displayPage = computed(() => this.page() + 1);

  private readonly destroyRef = inject(DestroyRef);
  private loadSeq = 0;

  ngOnInit(): void {
    this.route.queryParamMap
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        switchMap((params) => {
          const parsed = parseMyReportsQuery(params);
          this.tab.set(parsed.tab);
          this.status.set(parsed.status);
          this.query.set(parsed.q);
          this.page.set(parsed.page);
          const notice = params.get('notice');
          if (notice === 'deleted') {
            this.noticeKey.set('reports.noticeDeleted');
          } else if (notice === 'restored') {
            this.noticeKey.set('reports.noticeRestored');
          } else {
            this.noticeKey.set(null);
          }
          return this.loadReports();
        }),
      )
      .subscribe();
  }

  countFor(key: keyof StatusCounts): number {
    return this.counts()?.[key] ?? 0;
  }

  async exportCsv(): Promise<void> {
    if (this.exporting()) {
      return;
    }
    this.exporting.set(true);
    this.exportError.set(null);
    try {
      const blob = await firstValueFrom(
        this.api.exportComplaintsCsv(
          {
            status: this.status() || null,
            q: this.query() || null,
          },
          inlineErrorContext(),
        ),
      );
      downloadComplaintsCsv(blob);
    } catch {
      this.exportError.set('reports.exportFailed');
    } finally {
      this.exporting.set(false);
    }
  }

  onTab(id: string): void {
    void this.writeQuery({
      tab: id === 'deleted' ? 'deleted' : 'active',
      status: '',
      q: '',
      page: 0,
    });
  }

  onStatusTile(key: keyof StatusCounts): void {
    const next = this.status() === key ? '' : key;
    void this.writeQuery({
      tab: 'active',
      status: next,
      q: this.query(),
      page: 0,
    });
  }

  onStatusFilter(status: string): void {
    void this.writeQuery({
      tab: 'active',
      status,
      q: this.query(),
      page: 0,
    });
  }

  onSearch(q: string): void {
    void this.writeQuery({
      tab: 'active',
      status: this.status(),
      q,
      page: 0,
    });
  }

  onClearFilters(): void {
    void this.writeQuery({ tab: 'active', status: '', q: '', page: 0 });
  }

  onPage(displayPage: number): void {
    void this.writeQuery({
      tab: this.tab(),
      status: this.status(),
      q: this.query(),
      page: Math.max(0, displayPage - 1),
    });
  }

  async restore(item: DeletedComplaintListItem): Promise<void> {
    this.errorKey.set(null);
    this.restoringId.set(item.id);
    try {
      await firstValueFrom(this.api.restoreComplaint(item.id));
      void this.router.navigate(['/reports'], {
        queryParams: { tab: 'active', notice: 'restored' },
      });
    } catch (error) {
      if (!(error instanceof ApiProblemError)) {
        this.errorKey.set('reports.restoreFailed');
      } else if (
        error.problem.code !== 'STATUS_CONFLICT' &&
        error.problem.code !== 'REPORT_NOT_FOUND'
      ) {
        this.errorKey.set('reports.restoreFailed');
      }
    } finally {
      this.restoringId.set(null);
    }
  }

  private async writeQuery(next: {
    tab: MyReportsTab;
    status: string;
    q: string;
    page: number;
  }): Promise<void> {
    await this.router.navigate(['/reports'], {
      queryParams: myReportsQueryParams(next),
    });
  }

  private loadReports() {
    const seq = ++this.loadSeq;
    this.loading.set(true);
    this.errorKey.set(null);
    const request =
      this.tab() === 'deleted'
        ? this.api.listMyDeletedComplaints(this.page(), inlineErrorContext()).pipe(
            map((page) => {
              this.deletedItems.set([...page.items]);
              this.totalPages.set(Math.max(1, page.totalPages));
              this.activeItems.set([]);
              return null;
            }),
          )
        : this.api
            .listMyComplaints(
              {
                status: this.status() || null,
                q: this.query() || null,
                page: this.page(),
              },
              inlineErrorContext(),
            )
            .pipe(
              map((result) => {
                this.activeItems.set([...result.page.items]);
                this.counts.set(result.counts);
                this.totalPages.set(Math.max(1, result.page.totalPages));
                this.deletedItems.set([]);
                return null;
              }),
            );

    return request.pipe(
      catchError((error: unknown) => {
        this.activeItems.set([]);
        this.deletedItems.set([]);
        if (error instanceof ApiProblemError) {
          const code = error.problem.code;
          if (code === 'PAGE_INVALID' || code === 'STATUS_FILTER_INVALID') {
            this.errorKey.set(`errors.${code}`);
            return of(null);
          }
          if (
            error.problem.status === 413 ||
            error.problem.status === 503 ||
            error.problem.status === 500
          ) {
            navigateUnhandledProblem(this.router, error);
            return of(null);
          }
        }
        this.errorKey.set('reports.loadFailed');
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
