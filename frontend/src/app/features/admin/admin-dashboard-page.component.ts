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
  templateUrl: './admin-dashboard-page.component.html',
  styleUrl: './admin-dashboard-page.component.css',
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
    const dashboard = this.dashboard();
    if (!dashboard) {
      return [];
    }
    return dashboard.departmentWorkload.map((item) => ({
      label: this.transloco.translate(`catalogue.departments.${item.department.code}`),
      open: item.open,
      overdue: item.overdue,
      closed: item.closed,
    }));
  });

  readonly zoneItems = computed((): CpBarListItem[] => {
    const dashboard = this.dashboard();
    if (!dashboard) {
      return [];
    }
    return dashboard.byZone.map((item) => ({
      label: zoneDisplayName(item.zoneCode, this.zones(), this.preferences.language()),
      value: item.count,
    }));
  });

  readonly serviceItems = computed((): CpBarListItem[] => {
    const dashboard = this.dashboard();
    if (!dashboard) {
      return [];
    }
    return dashboard.topServices.map((item) => ({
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
