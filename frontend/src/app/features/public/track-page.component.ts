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
import { ApiClient } from '../../core/api-client';
import type { CatalogueView } from '../../core/contracts/catalogue';
import type { PublicTrackingView } from '../../core/contracts/public';
import type { ZonesView } from '../../core/contracts/locations';
import { ApiProblemError } from '../../core/contracts/problem';
import { markProblemHandled } from '../../core/interceptors/problem.interceptor';
import { PreferenceService } from '../../core/preference.service';
import { zoneDisplayName } from '../../core/zone-label';
import { TimeFormat } from '../../core/time-format';
import { CpButtonComponent } from '../../shared/actions/cp-button.component';
import {
  CpDetailListComponent,
  type CpDetailListItem,
} from '../../shared/display/cp-detail-list.component';
import { CpLoadingIndicatorComponent } from '../../shared/feedback/cp-loading-indicator.component';
import { CpMessageBannerComponent } from '../../shared/feedback/cp-message-banner.component';
import { CpFormFieldComponent } from '../../shared/forms/cp-form-field.component';
import { CpOverdueBadgeComponent } from '../../shared/labels/cp-overdue-badge.component';
import {
  CpStatusChipComponent,
  type ComplaintStatus,
} from '../../shared/labels/cp-status-chip.component';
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
  template: `
    <section class="cp-track-page">
      <div class="cp-track-page__search">
        <h1 tabindex="-1">{{ 'track.title' | transloco }}</h1>
        <form class="cp-track-page__form" (ngSubmit)="submit()">
          <cp-form-field labelKey="track.referenceLabel" controlId="cp-track-reference">
            <input
              id="cp-track-reference"
              class="cp-track-page__input"
              name="reference"
              autocomplete="off"
              spellcheck="false"
              [ngModel]="referenceInput()"
              (ngModelChange)="referenceInput.set($event)"
            />
          </cp-form-field>
          <cp-button type="submit" variant="primary" [busy]="loading()">{{
            'track.action' | transloco
          }}</cp-button>
        </form>
        @if (notFound()) {
          <cp-message-banner tone="error" bodyKey="errors.TRACKING_NOT_FOUND" />
          <p class="cp-track-page__advice">{{ 'track.checkNumber' | transloco }}</p>
        }
        @if (loadError(); as err) {
          <cp-message-banner tone="error" [bodyKey]="err" />
        }
      </div>

      @if (loading()) {
        <cp-loading-indicator />
      } @else if (result(); as item) {
        <article class="cp-track-page__result" aria-live="polite">
          <p class="cp-track-page__ref">{{ item.reference }}</p>
          <h2 #resultHeading tabindex="-1" class="cp-track-page__title">{{ item.title }}</h2>
          <p class="cp-track-page__service">
            {{ categoryLabel(item) }} · {{ departmentLabel(item) }}
          </p>
          <div class="cp-track-page__chips">
            <cp-status-chip [status]="asStatus(item.status)" size="lg" />
            @if (item.overdue && item.status !== 'REJECTED') {
              <cp-overdue-badge />
            }
          </div>
          <cp-stepper [status]="asStatus(item.status)" />
          <cp-detail-list [items]="factItems()" />
          <section>
            <h3>{{ 'track.timeline' | transloco }}</h3>
            <cp-timeline [events]="timelineEvents()" variant="public" />
          </section>
          <cp-message-banner tone="info" bodyKey="track.privacyNote" />
        </article>
      } @else if (!notFound() && !loadError()) {
        <div class="cp-track-page__help">
          <article>
            <h2>{{ 'track.helpFindTitle' | transloco }}</h2>
            <p>{{ 'track.helpFindBody' | transloco }}</p>
          </article>
          <article>
            <h2>{{ 'track.helpShownTitle' | transloco }}</h2>
            <p>{{ 'track.helpShownBody' | transloco }}</p>
          </article>
          <article>
            <h2>{{ 'track.helpSignInTitle' | transloco }}</h2>
            <p>{{ 'track.helpSignInBody' | transloco }}</p>
          </article>
        </div>
      }
    </section>
  `,
  styles: `
    .cp-track-page {
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-5);
      max-width: 56rem;
      margin: 0 auto;
    }
    .cp-track-page__search {
      max-width: 45rem;
      margin: 0 auto;
      width: 100%;
      padding: var(--cp-space-4);
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-bg-surface);
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-3);
    }
    .cp-track-page h1 {
      margin: 0;
      font-size: var(--cp-font-size-h1);
    }
    .cp-track-page__form {
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-3);
    }
    .cp-track-page__input {
      width: 100%;
      min-height: var(--cp-touch-target);
      padding: 0 var(--cp-space-3);
      border: var(--cp-border-width-1) solid var(--cp-color-border-control);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-bg-surface);
      color: var(--cp-color-text-primary);
      font-family: var(--cp-font-mono, ui-monospace, monospace);
      font-size: inherit;
    }
    .cp-track-page__input:focus-visible {
      outline: var(--cp-border-width-focus) solid var(--cp-color-focus-ring);
      outline-offset: var(--cp-focus-offset);
    }
    .cp-track-page__advice {
      margin: 0;
      color: var(--cp-color-text-secondary);
    }
    .cp-track-page__help {
      display: grid;
      gap: var(--cp-space-4);
    }
    .cp-track-page__help article {
      padding: var(--cp-space-4);
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-bg-surface);
    }
    .cp-track-page__help h2 {
      margin: 0 0 var(--cp-space-2);
      font-size: var(--cp-font-size-h3);
    }
    .cp-track-page__help p,
    .cp-track-page__service {
      margin: 0;
      color: var(--cp-color-text-secondary);
    }
    .cp-track-page__result {
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-4);
      padding: var(--cp-space-4);
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-md);
      background: var(--cp-color-bg-surface);
    }
    .cp-track-page__ref {
      margin: 0;
      font-family: var(--cp-font-mono, ui-monospace, monospace);
      font-size: 1.25rem;
    }
    .cp-track-page__title {
      margin: 0;
      font-size: var(--cp-font-size-h2);
    }
    .cp-track-page__chips {
      display: flex;
      flex-wrap: wrap;
      gap: var(--cp-space-2);
    }
    @media (min-width: 40rem) {
      .cp-track-page__form {
        flex-direction: row;
        align-items: flex-end;
      }
    }
    @media (min-width: 56rem) {
      .cp-track-page__help {
        grid-template-columns: repeat(3, minmax(0, 1fr));
      }
    }
  `,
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
      status: (event.status as ComplaintStatus | null) ?? null,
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

  asStatus(status: string): ComplaintStatus {
    return status as ComplaintStatus;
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
      const item = await firstValueFrom(this.api.getPublicTracking(reference));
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
      if (error instanceof ApiProblemError) {
        markProblemHandled(error);
      }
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
