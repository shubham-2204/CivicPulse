import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { firstValueFrom } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import type { OfficerDashboardView } from '../../core/contracts/officer';
import { TimeFormat } from '../../core/formatting/time-format';
import { CpPageHeaderComponent } from '../../shared/display/cp-page-header.component';
import { formatAverageHours } from '../../shared/display/average-hours';
import { CpKpiTileComponent } from '../../shared/display/cp-kpi-tile.component';
import { CpEmptyStateComponent } from '../../shared/feedback/cp-empty-state.component';
import { CpLoadingIndicatorComponent } from '../../shared/feedback/cp-loading-indicator.component';
import { CpMessageBannerComponent } from '../../shared/feedback/cp-message-banner.component';
import { CpOverdueBadgeComponent } from '../../shared/labels/cp-overdue-badge.component';

/** SCR-14 Officer dashboard (IMP-146). Tile destinations follow OD-3 (TRD §33.7). */
@Component({
  selector: 'cp-officer-dashboard-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    TranslocoPipe,
    CpPageHeaderComponent,
    CpKpiTileComponent,
    CpEmptyStateComponent,
    CpLoadingIndicatorComponent,
    CpMessageBannerComponent,
    CpOverdueBadgeComponent,
  ],
  template: `
    <section class="cp-officer-dashboard">
      <cp-page-header
        titleKey="officerDashboard.title"
        descriptionKey="officerDashboard.description"
      />

      @if (loading()) {
        <cp-loading-indicator />
      } @else if (errorKey(); as err) {
        <cp-message-banner tone="error" [bodyKey]="err" />
      } @else if (dashboard(); as data) {
        <div class="cp-officer-dashboard__tiles">
          <cp-kpi-tile
            variant="linked"
            labelKey="officerDashboard.tileNew"
            [value]="data.tiles.newAssignments"
            routerLink="/officer/work"
            [queryParams]="{ status: 'ASSIGNED' }"
            statusBorder="ASSIGNED"
          />
          <cp-kpi-tile
            variant="linked"
            labelKey="officerDashboard.tileInProgress"
            [value]="data.tiles.inProgress"
            routerLink="/officer/work"
            [queryParams]="{ status: 'IN_PROGRESS' }"
            statusBorder="IN_PROGRESS"
          />
          <cp-kpi-tile
            variant="linked"
            labelKey="officerDashboard.tileAwaiting"
            [value]="data.tiles.awaitingCitizenCheck"
            routerLink="/officer/work"
            [queryParams]="{ status: 'RESOLVED' }"
            statusBorder="RESOLVED"
          />
          <cp-kpi-tile
            variant="linked"
            labelKey="officerDashboard.tileOverdue"
            [value]="data.tiles.overdue"
            routerLink="/officer/dashboard"
            fragment="needs-attention-heading"
          />
          <cp-kpi-tile
            variant="linked"
            labelKey="officerDashboard.tileClosed"
            [value]="data.tiles.verifiedClosed"
            routerLink="/officer/work"
            [queryParams]="{ status: 'CLOSED' }"
            statusBorder="CLOSED"
          />
          <cp-kpi-tile
            variant="linked"
            labelKey="officerDashboard.tileAverage"
            [value]="averageLabel(data.tiles.averageHoursToClosure)"
            unitKey="officerDashboard.hoursUnit"
            routerLink="/insights"
          />
        </div>

        <div class="cp-officer-dashboard__lists">
          <section class="cp-officer-dashboard__card" aria-labelledby="needs-attention-heading">
            <h2 id="needs-attention-heading" tabindex="-1">
              {{ 'officerDashboard.needsAttention' | transloco }}
            </h2>
            @if (data.needsAttention.length === 0) {
              <cp-empty-state messageKey="officerDashboard.emptyAttention" />
            } @else {
              <ul class="cp-officer-dashboard__rows">
                @for (item of data.needsAttention; track item.id) {
                  <li>
                    <a [routerLink]="['/complaints', item.id]">
                      <span class="cp-officer-dashboard__ref">{{ item.reference }}</span>
                      <span>{{ item.title }}</span>
                      <span>{{ categoryLabel(item.category.code) }}</span>
                      <span>{{ format.formatDateTime(item.dueAt) }}</span>
                      @if (item.overdue) {
                        <cp-overdue-badge />
                      }
                    </a>
                  </li>
                }
              </ul>
            }
          </section>

          <section class="cp-officer-dashboard__card" aria-labelledby="latest-heading">
            <h2 id="latest-heading">{{ 'officerDashboard.latest' | transloco }}</h2>
            @if (data.latest.length === 0) {
              <cp-empty-state messageKey="officerDashboard.emptyLatest" />
            } @else {
              <ul class="cp-officer-dashboard__rows">
                @for (item of data.latest; track item.id) {
                  <li>
                    <a [routerLink]="['/complaints', item.id]">
                      <span class="cp-officer-dashboard__ref">{{ item.reference }}</span>
                      <span>{{ item.title }}</span>
                      <span>{{ categoryLabel(item.category.code) }}</span>
                      <span>{{ format.formatDateTime(item.dueAt) }}</span>
                    </a>
                  </li>
                }
              </ul>
            }
          </section>
        </div>
      }
    </section>
  `,
  styles: `
    .cp-officer-dashboard {
      max-width: var(--cp-container-data, 80rem);
      margin: 0 auto;
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-5);
    }
    .cp-officer-dashboard__tiles {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(13rem, 1fr));
      gap: var(--cp-space-3);
    }
    .cp-officer-dashboard__lists {
      display: grid;
      gap: var(--cp-space-4);
    }
    @media (min-width: 56rem) {
      .cp-officer-dashboard__lists {
        grid-template-columns: 1fr 1fr;
      }
    }
    .cp-officer-dashboard__card {
      padding: var(--cp-space-4);
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-bg-surface);
    }
    .cp-officer-dashboard__card h2 {
      margin: 0 0 var(--cp-space-3);
      font-size: var(--cp-font-size-h3);
    }
    .cp-officer-dashboard__rows {
      list-style: none;
      margin: 0;
      padding: 0;
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-2);
    }
    .cp-officer-dashboard__rows a {
      display: grid;
      gap: var(--cp-space-1);
      color: inherit;
      text-decoration: none;
    }
    .cp-officer-dashboard__ref {
      font-size: var(--cp-font-size-caption);
      color: var(--cp-color-text-muted);
    }
    @media (max-width: 39.99rem) {
      .cp-officer-dashboard__tiles {
        grid-template-columns: 1fr 1fr;
      }
    }
  `,
})
export class OfficerDashboardPageComponent implements OnInit {
  private readonly api = inject(ApiClient);
  private readonly transloco = inject(TranslocoService);
  readonly format = inject(TimeFormat);

  readonly loading = signal(true);
  readonly errorKey = signal<string | null>(null);
  readonly dashboard = signal<OfficerDashboardView | null>(null);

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
      this.dashboard.set(await firstValueFrom(this.api.getOfficerDashboard()));
    } catch {
      this.dashboard.set(null);
      this.errorKey.set('officerDashboard.loadFailed');
    } finally {
      this.loading.set(false);
    }
  }
}
