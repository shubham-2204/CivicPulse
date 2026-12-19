import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { firstValueFrom } from 'rxjs';
import { ApiClient } from '../../core/api-client';
import type { CommunityIssueSummaryView } from '../../core/contracts/community';
import type { ZonesView } from '../../core/contracts/locations';
import { PreferenceService } from '../../core/preference.service';
import { zoneDisplayName } from '../../core/zone-label';
import { ApiProblemError } from '../../core/contracts/problem';
import { markProblemHandled } from '../../core/interceptors/problem.interceptor';
import { SessionService } from '../../core/session.service';
import { TimeFormat } from '../../core/time-format';
import { CpButtonComponent } from '../../shared/actions/cp-button.component';
import {
  CpDetailListComponent,
  type CpDetailListItem,
} from '../../shared/display/cp-detail-list.component';
import { CpLoadingIndicatorComponent } from '../../shared/feedback/cp-loading-indicator.component';
import { CpMessageBannerComponent } from '../../shared/feedback/cp-message-banner.component';
import {
  CpPriorityChipComponent,
  type ComplaintPriority,
} from '../../shared/labels/cp-priority-chip.component';
import {
  CpStatusChipComponent,
  type ComplaintStatus,
} from '../../shared/labels/cp-status-chip.component';
import {
  CpProgressMeterComponent,
  type ProgressPercent,
} from '../../shared/lifecycle/cp-progress-meter.component';
import { CpStepperComponent } from '../../shared/lifecycle/cp-stepper.component';
import {
  CpTimelineComponent,
  type CpTimelineEvent,
} from '../../shared/lifecycle/cp-timeline.component';
import { CivicMapComponent } from '../../shared/map/civic-map.component';

/** SCR-09 community issue summary (IMP-158). Back destination is PD while AF leaves it open. */
@Component({
  selector: 'cp-community-issue-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    TranslocoPipe,
    CpStatusChipComponent,
    CpPriorityChipComponent,
    CpStepperComponent,
    CpProgressMeterComponent,
    CpDetailListComponent,
    CpTimelineComponent,
    CivicMapComponent,
    CpButtonComponent,
    CpLoadingIndicatorComponent,
    CpMessageBannerComponent,
  ],
  template: `
    <section class="cp-issue">
      <p>
        <a [routerLink]="backPath()">{{ 'community.issue.back' | transloco }}</a>
      </p>

      @if (loading()) {
        <cp-loading-indicator />
      } @else if (issue(); as item) {
        <h1 tabindex="-1">{{ item.title }} · {{ item.reference }}</h1>
        <div class="cp-issue__chips">
          <cp-status-chip [status]="asStatus(item.status)" size="lg" />
          <cp-priority-chip [priority]="asPriority(item.priority)" />
        </div>
        <cp-stepper [status]="asStatus(item.status)" />
        <cp-progress-meter
          [percent]="asProgress(item.progressPercent)"
          [status]="asStatus(item.status)"
          [showExplanation]="true"
        />

        <div class="cp-issue__layout">
          <div class="cp-issue__main">
            <cp-detail-list [items]="facts()" />
            <h2>{{ 'community.issue.timeline' | transloco }}</h2>
            <cp-timeline variant="public" [events]="timeline()" />
            <details class="cp-issue__priority">
              <summary>{{ 'community.issue.priorityHelp' | transloco }}</summary>
              <p>{{ 'community.issue.priorityBody' | transloco }}</p>
            </details>
          </div>
          <aside class="cp-issue__aside">
            <cp-civic-map
              [pin]="{ lat: item.latitude, lon: item.longitude }"
              [ariaLabel]="'community.issue.mapAria' | transloco"
            />
            @if (item.canSupport || item.supportedByMe) {
              @if (item.supportedByMe || supported()) {
                <cp-button
                  variant="secondary"
                  type="button"
                  [disabled]="true"
                  [ariaLabel]="
                    'community.support.supportedNamed' | transloco: { title: item.title }
                  "
                >
                  {{ 'community.support.supported' | transloco }}
                </cp-button>
              } @else {
                <cp-button
                  variant="primary"
                  type="button"
                  [busy]="supporting()"
                  [ariaLabel]="'community.support.named' | transloco: { title: item.title }"
                  (click)="onSupport()"
                >
                  {{ 'community.support.action' | transloco }}
                </cp-button>
              }
            }
            @if (supportError(); as err) {
              <cp-message-banner tone="error" [bodyKey]="err" />
            }
            @if (item.canOpenFullReport) {
              <p>
                <a [routerLink]="['/complaints', item.complaintId]">{{
                  'community.issue.openFull' | transloco
                }}</a>
              </p>
            }
          </aside>
        </div>
      }
    </section>
  `,
  styles: `
    .cp-issue h1 {
      margin: var(--cp-space-3) 0;
      font-size: var(--cp-font-size-h1);
    }
    .cp-issue__chips,
    .cp-issue__layout {
      display: flex;
      flex-wrap: wrap;
      gap: var(--cp-space-3);
    }
    .cp-issue__layout {
      margin-top: var(--cp-space-4);
      align-items: start;
    }
    .cp-issue__main {
      flex: 1 1 20rem;
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-4);
    }
    .cp-issue__aside {
      flex: 0 0 22rem;
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-3);
    }
    .cp-issue__aside cp-civic-map {
      height: 16rem;
    }
    .cp-issue__priority {
      padding: var(--cp-space-4);
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-bg-surface);
    }
    .cp-issue__supported {
      margin: 0;
      font-weight: var(--cp-font-weight-semibold);
    }
  `,
})
export class CommunityIssuePageComponent implements OnInit {
  private readonly api = inject(ApiClient);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly session = inject(SessionService);
  private readonly preferences = inject(PreferenceService);
  private readonly transloco = inject(TranslocoService);
  readonly format = inject(TimeFormat);

  readonly loading = signal(true);
  readonly issue = signal<CommunityIssueSummaryView | null>(null);
  readonly zones = signal<ZonesView | null>(null);
  readonly supporting = signal(false);
  readonly supported = signal(false);
  readonly supportError = signal<string | null>(null);

  readonly backPath = computed(() =>
    this.session.user()?.role === 'CITIZEN' ? '/community' : '/community/map',
  );

  readonly facts = computed((): CpDetailListItem[] => {
    const item = this.issue();
    if (!item) {
      return [];
    }
    return [
      {
        labelKey: 'community.issue.category',
        value: this.transloco.translate(`catalogue.categories.${item.category.code}`),
      },
      {
        labelKey: 'community.issue.zone',
        value: zoneDisplayName(item.zoneCode, this.zones(), this.preferences.language()),
      },
      { labelKey: 'community.issue.location', value: item.address },
      { labelKey: 'community.issue.citizens', value: String(item.reporterCount) },
      { labelKey: 'community.issue.supporters', value: String(item.supporterCount) },
      { labelKey: 'community.issue.reported', value: this.format.formatDateTime(item.createdAt) },
    ];
  });

  readonly timeline = computed((): CpTimelineEvent[] => {
    const item = this.issue();
    if (!item) {
      return [];
    }
    return item.publicTimeline.map((event) => ({
      code: event.eventCode,
      status: (event.status as ComplaintStatus | null) ?? null,
      occurredAt: event.at,
    }));
  });

  ngOnInit(): void {
    void this.load();
  }

  asStatus(status: string): ComplaintStatus {
    return status as ComplaintStatus;
  }

  asPriority(priority: string): ComplaintPriority {
    return (priority === 'HIGH' || priority === 'MEDIUM' ? priority : 'LOW') as ComplaintPriority;
  }

  asProgress(value: number): ProgressPercent {
    return (
      value === 25 || value === 50 || value === 85 || value === 100 ? value : 0
    ) as ProgressPercent;
  }

  async onSupport(): Promise<void> {
    const item = this.issue();
    if (!item || this.supporting()) {
      return;
    }
    this.supporting.set(true);
    this.supportError.set(null);
    try {
      const result = await firstValueFrom(this.api.supportCommunityIssue(item.complaintId));
      this.supported.set(true);
      this.issue.set({
        ...item,
        supportedByMe: true,
        canSupport: false,
        supporterCount: result.supporterCount,
      });
    } catch (error) {
      if (error instanceof ApiProblemError) {
        markProblemHandled(error);
        const code = error.problem.code;
        this.supportError.set(
          code === 'SUPPORT_OWN' || code === 'SUPPORT_INACTIVE'
            ? `errors.${code}`
            : 'community.supportFailed',
        );
      }
    } finally {
      this.supporting.set(false);
    }
  }

  private async load(): Promise<void> {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    if (!Number.isInteger(id) || id <= 0) {
      void this.router.navigate(['/error', 'report-missing']);
      return;
    }
    try {
      const [summary, zones] = await Promise.all([
        firstValueFrom(this.api.getCommunityIssue(id)),
        firstValueFrom(this.api.getZones()).catch(() => null),
      ]);
      this.issue.set(summary);
      this.zones.set(zones);
      this.supported.set(summary.supportedByMe);
    } catch (error) {
      const status =
        error instanceof ApiProblemError
          ? error.problem.status
          : error instanceof HttpErrorResponse
            ? error.status
            : 0;
      const code =
        error instanceof ApiProblemError
          ? error.problem.code
          : error instanceof HttpErrorResponse &&
              error.error &&
              typeof error.error === 'object' &&
              'code' in error.error
            ? String((error.error as { code?: string }).code)
            : undefined;
      if (error instanceof ApiProblemError) {
        markProblemHandled(error);
      }
      if (code === 'REPORT_NOT_FOUND' || status === 404) {
        void this.router.navigate(['/error', 'report-missing']);
        return;
      }
      void this.router.navigate(['/error', 'other-failure']);
    } finally {
      this.loading.set(false);
    }
  }
}
