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
import { ApiProblemError } from '../../core/contracts/problem';
import { markProblemHandled } from '../../core/interceptors/problem.interceptor';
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
  template: `
    <section class="cp-insights">
      <cp-page-header titleKey="insights.title">
        <div pageActions>
          <cp-button variant="secondary" [busy]="exporting()" (click)="exportCsv()">{{
            'insights.exportCsv' | transloco
          }}</cp-button>
        </div>
      </cp-page-header>

      @if (scopeKey(); as key) {
        <p class="cp-insights__scope">
          <cp-tag [labelKey]="key" />
        </p>
      }

      @if (exportError(); as err) {
        <cp-message-banner tone="error" [bodyKey]="err" />
      }

      @if (loading()) {
        <cp-loading-indicator />
      } @else if (errorKey(); as err) {
        <cp-message-banner tone="error" [bodyKey]="err" />
      } @else if (insights(); as data) {
        <div class="cp-insights__tiles">
          @for (tile of statusTiles; track tile.key) {
            <cp-kpi-tile
              [labelKey]="tile.labelKey"
              [value]="data.statusCounts[tile.key]"
              [statusBorder]="tile.key"
            />
          }
          <div class="cp-insights__average">
            <cp-kpi-tile
              labelKey="insights.tileAverage"
              [value]="averageLabel(data.averageHoursToClosure)"
              unitKey="insights.hoursUnit"
            />
            @if (!hasAverage(data.averageHoursToClosure)) {
              <span class="cp-visually-hidden">{{ 'insights.averageNoData' | transloco }}</span>
            }
          </div>
          <cp-kpi-tile labelKey="insights.tileOverdue" [value]="data.overdueCount" />
          <cp-kpi-tile labelKey="insights.tileZones" [value]="data.zonesWithComplaints" />
        </div>

        <div class="cp-insights__charts">
          <cp-bar-list titleKey="insights.byServiceTitle" [items]="serviceItems()" />
          <cp-bar-list titleKey="insights.byZoneTitle" [items]="zoneItems()" />
        </div>

        @if (data.departmentWorkload) {
          <cp-bar-list
            titleKey="insights.workloadTitle"
            descriptionKey="insights.workloadDesc"
            [workloadItems]="workloadItems()"
          />
        }
      }
    </section>
  `,
  styles: `
    .cp-insights {
      max-width: var(--cp-container-wide);
      margin: 0 auto;
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-5);
    }
    .cp-insights__scope {
      margin: 0;
    }
    .cp-insights__tiles {
      display: grid;
      grid-template-columns: repeat(2, minmax(0, 1fr));
      gap: var(--cp-space-3);
    }
    .cp-insights__charts {
      display: grid;
      gap: var(--cp-space-4);
    }
    .cp-insights__average {
      position: relative;
    }
    .cp-visually-hidden {
      position: absolute;
      width: 1px;
      height: 1px;
      padding: 0;
      margin: -1px;
      overflow: hidden;
      clip: rect(0, 0, 0, 0);
      white-space: nowrap;
    }
    @media (min-width: 56rem) {
      .cp-insights__tiles {
        grid-template-columns: repeat(3, minmax(0, 1fr));
      }
      .cp-insights__charts {
        grid-template-columns: 1fr 1fr;
      }
    }
  `,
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
    const data = this.insights();
    if (!data) {
      return [];
    }
    return data.byCategory
      .filter((item) => item.count > 0)
      .map((item) => ({
        label: this.transloco.translate(`catalogue.categories.${item.category.code}`),
        value: item.count,
      }));
  });

  readonly zoneItems = computed((): CpBarListItem[] => {
    const data = this.insights();
    if (!data) {
      return [];
    }
    return data.byZone
      .filter((item) => item.count > 0)
      .map((item) => ({
        label: this.zoneLabel(item.zoneCode),
        value: item.count,
      }));
  });

  readonly workloadItems = computed((): CpWorkloadItem[] => {
    this.activeTranslation();
    const data = this.insights();
    if (!data?.departmentWorkload) {
      return [];
    }
    return data.departmentWorkload.map((item) => ({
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
      const blob = await firstValueFrom(this.api.exportComplaintsCsv());
      downloadComplaintsCsv(blob);
    } catch (error) {
      if (error instanceof ApiProblemError) {
        markProblemHandled(error);
      }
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
        firstValueFrom(this.api.getInsights()),
        firstValueFrom(this.api.getZones()).catch(() => null),
      ]);
      this.insights.set(insights);
      this.zones.set(zones);
    } catch (error) {
      if (error instanceof ApiProblemError) {
        markProblemHandled(error);
      }
      this.insights.set(null);
      this.errorKey.set('insights.loadFailed');
    } finally {
      this.loading.set(false);
    }
  }
}
