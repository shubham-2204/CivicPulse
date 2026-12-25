import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { firstValueFrom } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import type { InsightsView } from '../../core/contracts/insights';
import { inlineErrorContext } from '../../core/interceptors/problem.interceptor';
import { downloadComplaintsCsv } from '../../core/api/csv-download';
import { PreferenceService } from '../../core/preferences/preference.service';
import { CpPageHeaderComponent } from '../../shared/display/cp-page-header.component';
import { CpButtonComponent } from '../../shared/actions/cp-button.component';
import { formatAverageHours, hasAverageHours } from '../../shared/display/average-hours';
import { CpKpiTileComponent } from '../../shared/display/cp-kpi-tile.component';
import { CpLoadingIndicatorComponent } from '../../shared/feedback/cp-loading-indicator.component';
import { CpMessageBannerComponent } from '../../shared/feedback/cp-message-banner.component';
import {
  CpBarListComponent,
  type CpBarListItem,
  type CpWorkloadItem,
} from '../../shared/display/cp-bar-list.component';
import { CpTagComponent } from '../../shared/labels/cp-tag.component';
import type { ZonesView } from '../../core/contracts/locations';
import { zoneDisplayName } from '../../core/formatting/zone-label';

const STATUS_TILES = [
  { key: 'REPORTED' as const, labelKey: 'status.chip.REPORTED' },
  { key: 'ASSIGNED' as const, labelKey: 'status.chip.ASSIGNED' },
  { key: 'IN_PROGRESS' as const, labelKey: 'status.chip.IN_PROGRESS' },
  { key: 'RESOLVED' as const, labelKey: 'status.chip.RESOLVED' },
  { key: 'CLOSED' as const, labelKey: 'status.chip.CLOSED' },
  { key: 'REJECTED' as const, labelKey: 'status.chip.REJECTED' },
];

/** SCR-10 Insights (IMP-159). Tiles are static (DESIGN §14.11); empty average is "—" (OD-7). */
@Component({
  selector: 'cp-insights-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    TranslocoPipe,
    CpPageHeaderComponent,
    CpKpiTileComponent,
    CpBarListComponent,
    CpTagComponent,
    CpButtonComponent,
    CpLoadingIndicatorComponent,
    CpMessageBannerComponent,
  ],
  templateUrl: './insights-page.component.html',
  styleUrl: './insights-page.component.css',
})
export class InsightsPageComponent implements OnInit {
  private readonly api = inject(ApiClient);
  private readonly transloco = inject(TranslocoService);
  private readonly preferences = inject(PreferenceService);
  /** Emits once the active language's file is loaded, so translate() below is never stale. */
  private readonly activeTranslation = toSignal(this.transloco.selectTranslation());

  readonly statusTiles = STATUS_TILES;
  readonly loading = signal(true);
  readonly exporting = signal(false);
  readonly errorKey = signal<string | null>(null);
  readonly exportError = signal<string | null>(null);
  readonly insights = signal<InsightsView | null>(null);
  readonly zones = signal<ZonesView | null>(null);

  readonly scopeKey = computed(() => {
    const scope = this.insights()?.scope;
    if (scope === 'OWN') {
      return 'insights.scopeOwn';
    }
    if (scope === 'ASSIGNED') {
      return 'insights.scopeAssigned';
    }
    if (scope === 'ALL') {
      return 'insights.scopeAll';
    }
    return null;
  });

  readonly serviceItems = computed((): CpBarListItem[] => {
    this.activeTranslation();
    const insights = this.insights();
    if (!insights) {
      return [];
    }
    return insights.byCategory
      .filter((item) => item.count > 0)
      .map((item) => ({
        label: this.transloco.translate(`catalogue.categories.${item.category.code}`),
        value: item.count,
      }));
  });

  readonly zoneItems = computed((): CpBarListItem[] => {
    const insights = this.insights();
    if (!insights) {
      return [];
    }
    return insights.byZone
      .filter((item) => item.count > 0)
      .map((item) => ({
        label: this.zoneLabel(item.zoneCode),
        value: item.count,
      }));
  });

  readonly workloadItems = computed((): CpWorkloadItem[] => {
    this.activeTranslation();
    const insights = this.insights();
    if (!insights?.departmentWorkload) {
      return [];
    }
    return insights.departmentWorkload.map((item) => ({
      label: this.transloco.translate(`catalogue.departments.${item.department.code}`),
      open: item.open,
      overdue: item.overdue,
      closed: item.closed,
    }));
  });

  ngOnInit(): void {
    void this.load();
  }

  averageLabel(value: number | null | undefined): string {
    return formatAverageHours(value);
  }

  hasAverage(value: number | null | undefined): boolean {
    return hasAverageHours(value);
  }

  async exportCsv(): Promise<void> {
    if (this.exporting()) {
      return;
    }
    this.exporting.set(true);
    this.exportError.set(null);
    try {
      const blob = await firstValueFrom(
        this.api.exportComplaintsCsv(undefined, inlineErrorContext()),
      );
      downloadComplaintsCsv(blob);
    } catch {
      this.exportError.set('insights.exportFailed');
    } finally {
      this.exporting.set(false);
    }
  }

  private zoneLabel(code: string): string {
    return zoneDisplayName(code, this.zones(), this.preferences.language());
  }

  private async load(): Promise<void> {
    this.loading.set(true);
    this.errorKey.set(null);
    try {
      const [insights, zones] = await Promise.all([
        firstValueFrom(this.api.getInsights(inlineErrorContext())),
        firstValueFrom(this.api.getZones()).catch(() => null),
      ]);
      this.insights.set(insights);
      this.zones.set(zones);
    } catch {
      this.insights.set(null);
      this.errorKey.set('insights.loadFailed');
    } finally {
      this.loading.set(false);
    }
  }
}
