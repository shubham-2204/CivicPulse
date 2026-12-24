import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { firstValueFrom } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import type { AdminDashboardView } from '../../core/contracts/admin';
import type { ZonesView } from '../../core/contracts/locations';
import { PreferenceService } from '../../core/preferences/preference.service';
import { TimeFormat } from '../../core/formatting/time-format';
import { zoneDisplayName } from '../../core/formatting/zone-label';
import { CpPageHeaderComponent } from '../../shared/display/cp-page-header.component';
import { formatAverageHours } from '../../shared/display/average-hours';
import { CpKpiTileComponent } from '../../shared/display/cp-kpi-tile.component';
import { CpEmptyStateComponent } from '../../shared/feedback/cp-empty-state.component';
import { CpLoadingIndicatorComponent } from '../../shared/feedback/cp-loading-indicator.component';
import { CpMessageBannerComponent } from '../../shared/feedback/cp-message-banner.component';
import {
  CpBarListComponent,
  type CpBarListItem,
  type CpWorkloadItem,
} from '../../shared/display/cp-bar-list.component';
import { CpOverdueBadgeComponent } from '../../shared/labels/cp-overdue-badge.component';

/** SCR-11 Administrator dashboard (IMP-137). Tile destinations follow OD-3 (TRD §33.7). */
@Component({
  selector: 'cp-admin-dashboard-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    TranslocoPipe,
    CpPageHeaderComponent,
    CpKpiTileComponent,
    CpBarListComponent,
    CpEmptyStateComponent,
    CpLoadingIndicatorComponent,
    CpMessageBannerComponent,
    CpOverdueBadgeComponent,
  ],
  template: `
    <section class="cp-admin-dashboard">
      <cp-page-header titleKey="adminDashboard.title" descriptionKey="adminDashboard.description" />

      @if (loading()) {
        <cp-loading-indicator />
      } @else if (errorKey(); as err) {
        <cp-message-banner tone="error" [bodyKey]="err" />
      } @else if (dashboard(); as data) {
        <div class="cp-admin-dashboard__tiles">
          <cp-kpi-tile
            variant="linked"
            labelKey="adminDashboard.tileAll"
            [value]="data.tiles.all"
            routerLink="/admin/reports"
          />
          <cp-kpi-tile
            variant="linked"
            labelKey="adminDashboard.tileAwaiting"
            [value]="data.tiles.awaitingReview"
            routerLink="/admin/reports"
            [queryParams]="{ status: 'REPORTED' }"
            statusBorder="REPORTED"
          />
          <cp-kpi-tile
            variant="linked"
            labelKey="adminDashboard.tileAssigned"
            [value]="data.tiles.assignedOrInProgress"
            routerLink="/admin/reports"
            statusBorder="ASSIGNED"
          />
          <cp-kpi-tile
            variant="linked"
            labelKey="adminDashboard.tileOverdue"
            [value]="data.tiles.overdue"
            routerLink="/admin/dashboard"
            fragment="overdue-heading"
          />
          <cp-kpi-tile
            variant="linked"
            labelKey="adminDashboard.tileClosed"
            [value]="data.tiles.verifiedClosed"
            routerLink="/admin/reports"
            [queryParams]="{ status: 'CLOSED' }"
            statusBorder="CLOSED"
          />
          <cp-kpi-tile
            variant="linked"
            labelKey="adminDashboard.tileAverage"
            [value]="averageLabel(data.tiles.averageHoursToClosure)"
            unitKey="adminDashboard.hoursUnit"
            routerLink="/insights"
          />
          <cp-kpi-tile
            variant="linked"
            labelKey="adminDashboard.tileOfficers"
            [value]="data.tiles.activeOfficers"
            routerLink="/admin/officers"
          />
        </div>

        <div class="cp-admin-dashboard__attention">
          <section class="cp-admin-dashboard__card" aria-labelledby="awaiting-heading">
            <div class="cp-admin-dashboard__card-head">
              <h2 id="awaiting-heading">{{ 'adminDashboard.awaitingTitle' | transloco }}</h2>
              <a routerLink="/admin/reports" [queryParams]="{ status: 'REPORTED' }">{{
                'adminDashboard.viewAll' | transloco
              }}</a>
            </div>
            @if (data.awaitingReview.length === 0) {
              <cp-empty-state messageKey="adminDashboard.emptyAwaiting" />
            } @else {
              <ul class="cp-admin-dashboard__rows">
                @for (item of data.awaitingReview; track item.id) {
                  <li>
                    <a [routerLink]="['/complaints', item.id]">
                      <span class="cp-admin-dashboard__ref">{{ item.reference }}</span>
                      <span>{{ item.title }}</span>
                      <span>{{ categoryLabel(item.category.code) }}</span>
                      <span>{{ format.formatDateTime(item.dueAt) }}</span>
                    </a>
                  </li>
                }
              </ul>
            }
          </section>

          <section class="cp-admin-dashboard__card" aria-labelledby="overdue-heading">
            <div class="cp-admin-dashboard__card-head">
              <h2 id="overdue-heading" tabindex="-1">
                {{ 'adminDashboard.overdueTitle' | transloco }}
              </h2>
              <p class="cp-admin-dashboard__count">
                {{
                  'adminDashboard.overdueOf'
                    | transloco: { shown: data.overdue.length, total: data.overdueTotal }
                }}
              </p>
            </div>
            @if (data.overdue.length === 0) {
              <cp-empty-state messageKey="adminDashboard.emptyOverdue" />
            } @else {
              <ul class="cp-admin-dashboard__rows">
                @for (item of data.overdue; track item.id) {
                  <li>
                    <a [routerLink]="['/complaints', item.id]">
                      <span class="cp-admin-dashboard__ref">{{ item.reference }}</span>
                      <span>{{ item.title }}</span>
                      <span>{{ categoryLabel(item.category.code) }}</span>
                      <span>{{ format.formatDateTime(item.dueAt) }}</span>
                      <cp-overdue-badge />
                    </a>
                  </li>
                }
              </ul>
            }
          </section>
        </div>

        <cp-bar-list
          titleKey="adminDashboard.workloadTitle"
          descriptionKey="adminDashboard.workloadDesc"
          [workloadItems]="workloadItems()"
        />

        <div class="cp-admin-dashboard__charts">
          <cp-bar-list titleKey="adminDashboard.byZoneTitle" [items]="zoneItems()" />
          <section>
            <cp-bar-list titleKey="adminDashboard.topServicesTitle" [items]="serviceItems()" />
            <a class="cp-admin-dashboard__insights" routerLink="/insights">{{
              'adminDashboard.insightsLink' | transloco
            }}</a>
          </section>
        </div>
      }
    </section>
  `,
  styles: `
    .cp-admin-dashboard {
      max-width: var(--cp-container-data, 80rem);
      margin: 0 auto;
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-5);
    }
    .cp-admin-dashboard__tiles {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(13rem, 1fr));
      gap: var(--cp-space-3);
    }
    .cp-admin-dashboard__attention,
    .cp-admin-dashboard__charts {
      display: grid;
      gap: var(--cp-space-4);
    }
    @media (min-width: 56rem) {
      .cp-admin-dashboard__attention,
      .cp-admin-dashboard__charts {
        grid-template-columns: 1fr 1fr;
      }
    }
    .cp-admin-dashboard__card {
      padding: var(--cp-space-4);
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-bg-surface);
    }
    .cp-admin-dashboard__card-head {
      display: flex;
      justify-content: space-between;
      gap: var(--cp-space-3);
      align-items: baseline;
      margin-bottom: var(--cp-space-3);
    }
    .cp-admin-dashboard__card-head h2 {
      margin: 0;
      font-size: var(--cp-font-size-h3);
    }
    .cp-admin-dashboard__count {
      margin: 0;
      color: var(--cp-color-text-secondary);
    }
    .cp-admin-dashboard__rows {
      list-style: none;
      margin: 0;
      padding: 0;
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-2);
    }
    .cp-admin-dashboard__rows a {
      display: grid;
      gap: var(--cp-space-1);
      color: inherit;
      text-decoration: none;
    }
    .cp-admin-dashboard__ref {
      font-size: var(--cp-font-size-caption);
      color: var(--cp-color-text-muted);
    }
    .cp-admin-dashboard__insights {
      display: inline-block;
      margin-top: var(--cp-space-3);
    }
    @media (max-width: 39.99rem) {
      .cp-admin-dashboard__tiles {
        grid-template-columns: 1fr 1fr;
      }
    }
  `,
})
export class AdminDashboardPageComponent implements OnInit {
  private readonly api = inject(ApiClient);
  private readonly transloco = inject(TranslocoService);
  private readonly preferences = inject(PreferenceService);
  readonly format = inject(TimeFormat);

  readonly loading = signal(true);
  readonly errorKey = signal<string | null>(null);
  readonly dashboard = signal<AdminDashboardView | null>(null);
  readonly zones = signal<ZonesView | null>(null);

  readonly workloadItems = computed((): CpWorkloadItem[] => {
    const data = this.dashboard();
    if (!data) {
      return [];
    }
    return data.departmentWorkload.map((item) => ({
      label: this.transloco.translate(`catalogue.departments.${item.department.code}`),
      open: item.open,
      overdue: item.overdue,
      closed: item.closed,
    }));
  });

  readonly zoneItems = computed((): CpBarListItem[] => {
    const data = this.dashboard();
    if (!data) {
      return [];
    }
    return data.byZone.map((item) => ({
      label: zoneDisplayName(item.zoneCode, this.zones(), this.preferences.language()),
      value: item.count,
    }));
  });

  readonly serviceItems = computed((): CpBarListItem[] => {
    const data = this.dashboard();
    if (!data) {
      return [];
    }
    return data.topServices.map((item) => ({
      label: this.transloco.translate(`catalogue.categories.${item.category.code}`),
      value: item.count,
    }));
  });

  ngOnInit(): void {
    void this.load();
  }

  averageLabel(value: number | null | undefined): string {
    return formatAverageHours(value);
  }

  categoryLabel(code: string): string {
    return this.transloco.translate(`catalogue.categories.${code}`);
  }

  private async load(): Promise<void> {
    this.loading.set(true);
    this.errorKey.set(null);
    try {
      const [dashboard, zones] = await Promise.all([
        firstValueFrom(this.api.getAdminDashboard()),
        firstValueFrom(this.api.getZones()).catch(() => null),
      ]);
      this.dashboard.set(dashboard);
      this.zones.set(zones);
    } catch {
      this.dashboard.set(null);
      this.errorKey.set('adminDashboard.loadFailed');
    } finally {
      this.loading.set(false);
    }
  }
}
