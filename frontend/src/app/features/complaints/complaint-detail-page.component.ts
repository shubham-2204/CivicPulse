import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { catchError, finalize, forkJoin, map, merge, of, Subject, switchMap } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import type {
  ComplaintDetailView,
  SubmissionAcknowledgement,
  TimelineEventItem,
} from '../../core/contracts/complaints';
import type { ZonesView } from '../../core/contracts/locations';
import { zoneDisplayName } from '../../core/formatting/zone-label';
import { PreferenceService } from '../../core/preferences/preference.service';
import { TimeFormat } from '../../core/formatting/time-format';
import { CpButtonComponent } from '../../shared/actions/cp-button.component';
import { CpPageHeaderComponent } from '../../shared/display/cp-page-header.component';
import {
  CpDetailListComponent,
  type CpDetailListItem,
} from '../../shared/display/cp-detail-list.component';
import { CpLoadingIndicatorComponent } from '../../shared/feedback/cp-loading-indicator.component';
import { CpMessageBannerComponent } from '../../shared/feedback/cp-message-banner.component';
import { CpOverdueBadgeComponent } from '../../shared/labels/cp-overdue-badge.component';
import { CpStatusChipComponent } from '../../shared/labels/cp-status-chip.component';
import { CpTagComponent } from '../../shared/labels/cp-tag.component';
import { CpStepperComponent } from '../../shared/lifecycle/cp-stepper.component';
import {
  CpTimelineComponent,
  type CpTimelineEvent,
} from '../../shared/lifecycle/cp-timeline.component';
import { CivicMapComponent } from '../../shared/map/cp-civic-map.component';
import {
  ImageThumbnailsComponent,
  type ImageThumbItem,
} from '../../shared/media/cp-image-thumbnails.component';
import { navigateAfterSuccessfulDelete } from './post-delete-navigation';
import { BeforeAfterSliderComponent } from './before-after-slider.component';
import { AdminActionPanelsComponent } from './admin-action-panels.component';
import { CitizenActionPanelsComponent } from './citizen-action-panels.component';
import { OfficerActionPanelsComponent } from './officer-action-panels.component';
import { SubmissionAcknowledgementComponent } from './submission-acknowledgement.component';

/** SCR-06 Complaint detail (IMP-127) with citizen panels (IMP-128). */
@Component({
  selector: 'cp-complaint-detail-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    TranslocoPipe,
    CpPageHeaderComponent,
    CpButtonComponent,
    SubmissionAcknowledgementComponent,
    CpStepperComponent,
    CpStatusChipComponent,
    CpOverdueBadgeComponent,
    CpTagComponent,
    CpDetailListComponent,
    CpTimelineComponent,
    CivicMapComponent,
    ImageThumbnailsComponent,
    BeforeAfterSliderComponent,
    AdminActionPanelsComponent,
    OfficerActionPanelsComponent,
    CitizenActionPanelsComponent,
    CpLoadingIndicatorComponent,
    CpMessageBannerComponent,
  ],
  templateUrl: './complaint-detail-page.component.html',
  styleUrl: './complaint-detail-page.component.css',
})
export class ComplaintDetailPageComponent {
  private readonly api = inject(ApiClient);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly format = inject(TimeFormat);
  private readonly transloco = inject(TranslocoService);
  private readonly preferences = inject(PreferenceService);
  private readonly reloadIds = new Subject<number>();
  private loadSeq = 0;
  private readonly activeLang = toSignal(this.transloco.langChanges$, {
    initialValue: this.transloco.getActiveLang(),
  });

  readonly ack = signal<SubmissionAcknowledgement | null>(null);
  readonly detail = signal<ComplaintDetailView | null>(null);
  readonly loading = signal(true);
  readonly loadErrorKey = signal<string | null>(null);
  readonly updated = signal(false);
  readonly copied = signal(false);
  readonly zones = signal<ZonesView | null>(null);

  readonly factItems = computed((): CpDetailListItem[] => {
    this.activeLang();
    const detail = this.detail();
    if (!detail) {
      return [];
    }
    return [
      { labelKey: 'detail.category', value: this.categoryLabel(detail) },
      { labelKey: 'detail.department', value: this.departmentLabel(detail) },
      { labelKey: 'detail.address', value: detail.address },
      { labelKey: 'detail.zone', value: this.zoneLabel(detail.zoneCode) },
      {
        labelKey: 'detail.officer',
        value: detail.assignedOfficerName,
        placeholderKey: 'detail.awaitingAssignment',
      },
      { labelKey: 'detail.reportedBy', value: this.reportedByLabel(detail.reportedBy) },
      { labelKey: 'detail.createdAt', value: this.format.formatDateTime(detail.createdAt) },
      { labelKey: 'detail.dueAt', value: this.format.formatDateTime(detail.dueAt) },
      { labelKey: 'detail.lastUpdate', value: this.format.formatDateTime(detail.updatedAt) },
      {
        labelKey: 'detail.resolvedAt',
        value: detail.resolvedAt ? this.format.formatDateTime(detail.resolvedAt) : null,
      },
      {
        labelKey: 'detail.closedAt',
        value: detail.closedAt ? this.format.formatDateTime(detail.closedAt) : null,
      },
    ];
  });

  readonly thumbItems = computed((): ImageThumbItem[] => {
    const detail = this.detail();
    if (!detail) {
      return [];
    }
    return detail.evidence.map((item) => ({
      id: String(item.id),
      url: item.url,
      captionKey: item.purpose === 'REPAIR' ? 'detail.evidenceRepair' : 'detail.evidenceOriginal',
    }));
  });

  readonly beforeUrl = computed((): string | null => {
    const originals = this.detail()?.evidence.filter((e) => e.purpose === 'ORIGINAL') ?? [];
    return originals[0]?.url ?? null;
  });

  readonly afterUrl = computed((): string | null => {
    const repairs = this.detail()?.evidence.filter((e) => e.purpose === 'REPAIR') ?? [];
    return repairs.length ? (repairs[repairs.length - 1]?.url ?? null) : null;
  });

  readonly timelineEvents = computed((): CpTimelineEvent[] => {
    const lang = this.activeLang();
    const detail = this.detail();
    if (!detail) {
      return [];
    }
    return detail.timeline.map((event) => ({
      code: event.eventCode,
      status: event.toStatus,
      note: this.resolveTimelineNote(event, detail.anonymous, lang),
      actorDisplayName: event.actorName,
      occurredAt: event.createdAt,
    }));
  });

  private resolveTimelineNote(
    event: TimelineEventItem,
    anonymous: boolean,
    lang: string,
  ): string | null {
    if (lang === 'hi' && event.noteKind === 'SYSTEM') {
      const key =
        event.eventCode === 'REPORTED'
          ? anonymous
            ? 'timeline.systemNote.REPORTED_ANONYMOUS'
            : 'timeline.systemNote.REPORTED'
          : `timeline.systemNote.${event.eventCode}`;
      const translated = this.transloco.translate(key);
      if (translated && translated !== key && translated !== `${lang}.${key}`) {
        return translated;
      }
    }
    return event.note;
  }

  constructor() {
    const nav = this.router.currentNavigation();
    const state = (nav?.extras.state ?? history.state) as {
      acknowledgement?: SubmissionAcknowledgement;
    } | null;
    if (state?.acknowledgement) {
      this.ack.set(state.acknowledgement);
      history.replaceState({ ...history.state, acknowledgement: undefined }, '');
    }

    merge(this.route.paramMap.pipe(map((params) => Number(params.get('id')))), this.reloadIds)
      .pipe(
        takeUntilDestroyed(),
        switchMap((id) => this.loadDetail(id)),
      )
      .subscribe();
  }

  categoryLabel(detail: ComplaintDetailView): string {
    return this.transloco.translate(`catalogue.categories.${detail.category.code}`);
  }

  departmentLabel(detail: ComplaintDetailView): string {
    return this.transloco.translate(`catalogue.departments.${detail.department.code}`);
  }

  zoneLabel(code: string): string {
    return zoneDisplayName(code, this.zones(), this.preferences.language());
  }

  async copyReference(reference: string): Promise<void> {
    try {
      await navigator.clipboard.writeText(reference);
    } catch {
      // Keep the Copied label even when the Clipboard API is unavailable.
    }
    this.copied.set(true);
  }

  print(): void {
    window.print();
  }

  reportedByLabel(code: string): string {
    if (code === 'YOU') {
      return this.transloco.translate('detail.reportedYou');
    }
    if (code === 'ANONYMOUS') {
      return this.transloco.translate('detail.reportedAnonymous');
    }
    if (code === 'REGISTERED') {
      return this.transloco.translate('detail.reportedRegistered');
    }
    return code;
  }

  reload(): void {
    const id = this.detail()?.id;
    if (id) {
      this.reloadIds.next(id);
    }
  }

  onActionUpdated(): void {
    this.updated.set(true);
    this.reload();
  }

  onDeleted(): void {
    void navigateAfterSuccessfulDelete(this.router);
  }

  private loadDetail(id: number) {
    if (!Number.isFinite(id) || id <= 0) {
      this.loadErrorKey.set('complaints.loadFailed');
      this.loading.set(false);
      return of(null);
    }

    const seq = ++this.loadSeq;
    this.loading.set(true);
    this.loadErrorKey.set(null);
    return forkJoin({
      detail: this.api.getComplaintDetail(id),
      zones: this.api.getZones().pipe(catchError(() => of(null))),
    }).pipe(
      map(({ detail, zones }) => {
        this.detail.set(detail);
        this.zones.set(zones);
        return null;
      }),
      catchError(() => {
        this.detail.set(null);
        this.loadErrorKey.set('complaints.loadFailed');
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
