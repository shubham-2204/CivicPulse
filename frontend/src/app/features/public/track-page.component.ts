import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  computed,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { firstValueFrom } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import type { CatalogueView } from '../../core/contracts/catalogue';
import type { PublicTrackingView } from '../../core/contracts/public';
import type { ZonesView } from '../../core/contracts/locations';
import { ApiProblemError } from '../../core/contracts/problem';
import { inlineErrorContext } from '../../core/interceptors/problem.interceptor';
import { PreferenceService } from '../../core/preferences/preference.service';
import { zoneDisplayName } from '../../core/formatting/zone-label';
import { TimeFormat } from '../../core/formatting/time-format';
import { CpButtonComponent } from '../../shared/actions/cp-button.component';
import {
  CpDetailListComponent,
  type CpDetailListItem,
} from '../../shared/display/cp-detail-list.component';
import { CpLoadingIndicatorComponent } from '../../shared/feedback/cp-loading-indicator.component';
import { CpMessageBannerComponent } from '../../shared/feedback/cp-message-banner.component';
import { CpFormFieldComponent } from '../../shared/forms/cp-form-field.component';
import { CpOverdueBadgeComponent } from '../../shared/labels/cp-overdue-badge.component';
import { CpStatusChipComponent } from '../../shared/labels/cp-status-chip.component';
import { CpStepperComponent } from '../../shared/lifecycle/cp-stepper.component';
import {
  CpTimelineComponent,
  type CpTimelineEvent,
} from '../../shared/lifecycle/cp-timeline.component';

/** SCR-02 public tracking (IMP-160). Invalid, unknown and deleted share one message. */
@Component({
  selector: 'cp-track-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    FormsModule,
    TranslocoPipe,
    CpButtonComponent,
    CpFormFieldComponent,
    CpStatusChipComponent,
    CpOverdueBadgeComponent,
    CpStepperComponent,
    CpDetailListComponent,
    CpTimelineComponent,
    CpLoadingIndicatorComponent,
    CpMessageBannerComponent,
  ],
  templateUrl: './track-page.component.html',
  styleUrl: './track-page.component.css',
})
export class TrackPageComponent {
  private readonly api = inject(ApiClient);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly preferences = inject(PreferenceService);
  private readonly transloco = inject(TranslocoService);
  readonly format = inject(TimeFormat);

  private readonly resultHeading = viewChild<ElementRef<HTMLHeadingElement>>('resultHeading');
  private submittedByUser = false;
  private lookupSeq = 0;
  private routeReference = '';

  readonly referenceInput = signal('');
  readonly loading = signal(false);
  readonly notFound = signal(false);
  readonly loadError = signal<string | null>(null);
  readonly result = signal<PublicTrackingView | null>(null);
  readonly zones = signal<ZonesView | null>(null);
  readonly catalogue = signal<CatalogueView | null>(null);

  readonly factItems = computed((): CpDetailListItem[] => {
    const item = this.result();
    if (!item) {
      return [];
    }
    return [
      { labelKey: 'track.zone', value: this.zoneLabel(item.zoneCode) },
      { labelKey: 'track.submitted', value: this.format.formatDateTime(item.createdAt) },
      { labelKey: 'track.location', value: item.address },
      { labelKey: 'track.due', value: this.format.formatDateTime(item.dueAt) },
      { labelKey: 'track.lastUpdate', value: this.format.formatDateTime(item.updatedAt) },
    ];
  });

  readonly timelineEvents = computed((): CpTimelineEvent[] => {
    const item = this.result();
    if (!item) {
      return [];
    }
    return item.timeline.map((event) => ({
      code: event.eventCode,
      status: event.status,
      occurredAt: event.at,
    }));
  });

  constructor() {
    this.route.paramMap.pipe(takeUntilDestroyed()).subscribe((params) => {
      const reference = params.get('reference')?.trim() ?? '';
      this.routeReference = reference;
      void this.onRouteReference(reference);
    });
  }

  categoryLabel(item: PublicTrackingView): string {
    const match = this.catalogue()?.categories.find(
      (category) => category.name === item.category.name,
    );
    return match
      ? this.transloco.translate(`catalogue.categories.${match.code}`)
      : item.category.name;
  }

  departmentLabel(item: PublicTrackingView): string {
    const match = this.catalogue()?.departments.find(
      (department) => department.name === item.department.name,
    );
    return match
      ? this.transloco.translate(`catalogue.departments.${match.code}`)
      : item.department.name;
  }

  submit(): void {
    const reference = this.referenceInput().trim();
    this.submittedByUser = true;
    if (!reference) {
      void this.router.navigateByUrl('/track');
      return;
    }
    const current = this.routeReference;
    if (current === reference) {
      void this.lookup(reference);
      return;
    }
    void this.router.navigate(['/track', reference]);
  }

  private async onRouteReference(reference: string): Promise<void> {
    if (!reference) {
      this.lookupSeq += 1;
      this.loading.set(false);
      this.notFound.set(false);
      this.loadError.set(null);
      this.result.set(null);
      return;
    }
    this.referenceInput.set(reference);
    await this.lookup(reference);
  }

  private async lookup(reference: string): Promise<void> {
    const seq = ++this.lookupSeq;
    this.loading.set(true);
    this.notFound.set(false);
    this.loadError.set(null);
    this.result.set(null);
    try {
      if (!this.zones()) {
        void firstValueFrom(this.api.getZones())
          .then((zones) => this.zones.set(zones))
          .catch(() => this.zones.set(null));
      }
      if (!this.catalogue()) {
        void firstValueFrom(this.api.getCatalogue())
          .then((catalogue) => this.catalogue.set(catalogue))
          .catch(() => this.catalogue.set(null));
      }
      const item = await firstValueFrom(
        this.api.getPublicTracking(reference, inlineErrorContext()),
      );
      if (seq !== this.lookupSeq) {
        return;
      }
      this.result.set(item);
      if (this.submittedByUser) {
        queueMicrotask(() => this.resultHeading()?.nativeElement.focus());
      }
    } catch (error) {
      if (seq !== this.lookupSeq) {
        return;
      }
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
      if (code === 'TRACKING_NOT_FOUND' || status === 404) {
        this.notFound.set(true);
        return;
      }
      this.loadError.set('track.loadFailed');
    } finally {
      if (seq === this.lookupSeq) {
        this.loading.set(false);
      }
    }
  }

  private zoneLabel(code: string): string {
    return zoneDisplayName(code, this.zones(), this.preferences.language());
  }
}
