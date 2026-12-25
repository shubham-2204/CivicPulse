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
import type { CatalogueView } from '../../core/contracts/catalogue';
import type { ComplaintListItem } from '../../core/contracts/complaints';
import { ApiProblemError } from '../../core/contracts/problem';
import { downloadComplaintsCsv } from '../../core/api/csv-download';
import {
  inlineErrorContext,
  navigateUnhandledProblem,
} from '../../core/interceptors/problem.interceptor';
import { TimeFormat } from '../../core/formatting/time-format';
import { CpPageHeaderComponent } from '../../shared/display/cp-page-header.component';
import { CpButtonComponent } from '../../shared/actions/cp-button.component';
import { CpPaginationComponent } from '../../shared/display/cp-pagination.component';
import { CpEmptyStateComponent } from '../../shared/feedback/cp-empty-state.component';
import { CpLoadingIndicatorComponent } from '../../shared/feedback/cp-loading-indicator.component';
import { CpMessageBannerComponent } from '../../shared/feedback/cp-message-banner.component';
import { CpFilterBarComponent } from '../../shared/filters/cp-filter-bar.component';
import type { CpSelectOption } from '../../shared/forms/cp-select.component';
import { CpOverdueBadgeComponent } from '../../shared/labels/cp-overdue-badge.component';
import { CpStatusChipComponent } from '../../shared/labels/cp-status-chip.component';
import { CpTagComponent } from '../../shared/labels/cp-tag.component';
import { adminReportsQueryParams, parseAdminReportsQuery } from './pd01-admin-reports-query';

const STATUS_KEYS = [
  'REPORTED',
  'ASSIGNED',
  'IN_PROGRESS',
  'RESOLVED',
  'CLOSED',
  'REJECTED',
] as const;

/** SCR-12 All reports (IMP-135). PD-01 query syntax decided by OD-5 (AF-07). */
@Component({
  selector: 'cp-admin-reports-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    TranslocoPipe,
    CpPageHeaderComponent,
    CpButtonComponent,
    CpFilterBarComponent,
    CpPaginationComponent,
    CpStatusChipComponent,
    CpOverdueBadgeComponent,
    CpTagComponent,
    CpEmptyStateComponent,
    CpLoadingIndicatorComponent,
    CpMessageBannerComponent,
  ],
  templateUrl: './admin-reports-page.component.html',
  styleUrl: './admin-reports-page.component.css',
})
export class AdminReportsPageComponent implements OnInit {
  private readonly api = inject(ApiClient);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  readonly format = inject(TimeFormat);

  readonly statusOptions: CpSelectOption[] = STATUS_KEYS.map((key) => ({
    value: key,
    labelKey: `status.${key}`,
  }));

  readonly status = signal('');
  readonly categoryId = signal('');
  readonly query = signal('');
  readonly page = signal(0);
  readonly loading = signal(true);
  readonly items = signal<ComplaintListItem[]>([]);
  readonly totalPages = signal(1);
  readonly errorKey = signal<string | null>(null);
  readonly catalogue = signal<CatalogueView | null>(null);
  readonly exporting = signal(false);
  readonly exportError = signal<string | null>(null);

  readonly displayPage = computed(() => this.page() + 1);

  readonly categoryOptions = computed<CpSelectOption[]>(() =>
    (this.catalogue()?.categories ?? []).map((category) => ({
      value: String(category.id),
      labelKey: `catalogue.categories.${category.code}`,
    })),
  );

  private readonly destroyRef = inject(DestroyRef);
  private loadSeq = 0;

  ngOnInit(): void {
    void this.loadCatalogue();
    this.route.queryParamMap
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        switchMap((params) => {
          const parsed = parseAdminReportsQuery(params);
          this.status.set(parsed.status);
          this.categoryId.set(parsed.categoryId);
          this.query.set(parsed.q);
          this.page.set(parsed.page);
          return this.loadReports();
        }),
      )
      .subscribe();
  }

  onStatus(status: string): void {
    void this.writeQuery({
      status,
      categoryId: this.categoryId(),
      q: this.query(),
      page: 0,
    });
  }

  onCategory(categoryId: string): void {
    void this.writeQuery({
      status: this.status(),
      categoryId,
      q: this.query(),
      page: 0,
    });
  }

  onSearch(q: string): void {
    void this.writeQuery({
      status: this.status(),
      categoryId: this.categoryId(),
      q,
      page: 0,
    });
  }

  onClear(): void {
    void this.writeQuery({ status: '', categoryId: '', q: '', page: 0 });
  }

  async exportCsv(): Promise<void> {
    if (this.exporting()) {
      return;
    }
    this.exporting.set(true);
    this.exportError.set(null);
    try {
      const category = Number(this.categoryId());
      const blob = await firstValueFrom(
        this.api.exportComplaintsCsv(
          {
            status: this.status() || null,
            q: this.query() || null,
            categoryId: Number.isFinite(category) && category > 0 ? category : null,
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

  onPage(displayPage: number): void {
    void this.writeQuery({
      status: this.status(),
      categoryId: this.categoryId(),
      q: this.query(),
      page: Math.max(0, displayPage - 1),
    });
  }

  private async loadCatalogue(): Promise<void> {
    try {
      this.catalogue.set(await firstValueFrom(this.api.getCatalogue()));
    } catch {
      this.catalogue.set({ departments: [], categories: [] });
    }
  }

  private async writeQuery(next: {
    status: string;
    categoryId: string;
    q: string;
    page: number;
  }): Promise<void> {
    await this.router.navigate(['/admin/reports'], {
      queryParams: adminReportsQueryParams(next),
    });
  }

  private loadReports() {
    const seq = ++this.loadSeq;
    this.loading.set(true);
    this.errorKey.set(null);
    const category = Number(this.categoryId());
    return this.api
      .listAdminComplaints(
        {
          status: this.status() || null,
          q: this.query() || null,
          categoryId: Number.isFinite(category) && category > 0 ? category : null,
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
            if (
              code === 'PAGE_INVALID' ||
              code === 'STATUS_FILTER_INVALID' ||
              code === 'CATEGORY_INVALID'
            ) {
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
          this.errorKey.set('adminReports.loadFailed');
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
