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
import { ApiClient } from '../../core/api/api-client';
import type { CommunityIssueSummaryView } from '../../core/contracts/community';
import type { ZonesView } from '../../core/contracts/locations';
import { PreferenceService } from '../../core/preferences/preference.service';
import { zoneDisplayName } from '../../core/formatting/zone-label';
import { ApiProblemError } from '../../core/contracts/problem';
import { inlineErrorContext } from '../../core/interceptors/problem.interceptor';
import { SessionService } from '../../core/session/session.service';
import { TimeFormat } from '../../core/formatting/time-format';
import { CpButtonComponent } from '../../shared/actions/cp-button.component';
import {
  CpDetailListComponent,
  type CpDetailListItem,
} from '../../shared/display/cp-detail-list.component';
import { CpLoadingIndicatorComponent } from '../../shared/feedback/cp-loading-indicator.component';
import { CpMessageBannerComponent } from '../../shared/feedback/cp-message-banner.component';
import { CpPriorityChipComponent } from '../../shared/labels/cp-priority-chip.component';
import { CpStatusChipComponent } from '../../shared/labels/cp-status-chip.component';
import {
  CpProgressMeterComponent,
  type ProgressPercent,
} from '../../shared/lifecycle/cp-progress-meter.component';
import { CpStepperComponent } from '../../shared/lifecycle/cp-stepper.component';
import {
  CpTimelineComponent,
  type CpTimelineEvent,
} from '../../shared/lifecycle/cp-timeline.component';
import { CivicMapComponent } from '../../shared/map/cp-civic-map.component';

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
  templateUrl: './community-issue-page.component.html',
  styleUrl: './community-issue-page.component.css',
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
      status: event.status,
      occurredAt: event.at,
    }));
  });

  ngOnInit(): void {
    void this.load();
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
      const result = await firstValueFrom(
        this.api.supportCommunityIssue(item.complaintId, inlineErrorContext()),
      );
      this.supported.set(true);
      this.issue.set({
        ...item,
        supportedByMe: true,
        canSupport: false,
        supporterCount: result.supporterCount,
      });
    } catch (error) {
      if (error instanceof ApiProblemError) {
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
        firstValueFrom(this.api.getCommunityIssue(id, inlineErrorContext())),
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
