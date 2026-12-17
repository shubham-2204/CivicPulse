import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import type { SubmissionAcknowledgement } from '../../core/contracts/complaints';
import { CpPageHeaderComponent } from '../../layout/cp-page-header.component';
import { SubmissionAcknowledgementComponent } from './submission-acknowledgement.component';

/**
 * Minimal SCR-06 shell for IMP-125 acknowledgement.
 * Full detail UI arrives in IMP-127; acknowledgement is shown once from router state.
 */
@Component({
  selector: 'cp-complaint-detail-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe, CpPageHeaderComponent, SubmissionAcknowledgementComponent],
  template: `
    <section class="cp-complaint-detail">
      <cp-page-header titleKey="complaints.detailTitle" />
      @if (ack(); as acknowledgement) {
        <cp-submission-acknowledgement [data]="acknowledgement" />
      }
      <p class="cp-complaint-detail__note">{{ 'complaints.detailPlaceholder' | transloco }}</p>
    </section>
  `,
  styles: `
    .cp-complaint-detail {
      max-width: var(--cp-container-form);
      margin: 0 auto;
    }
    .cp-complaint-detail__note {
      color: var(--cp-color-text-secondary);
    }
  `,
})
export class ComplaintDetailPageComponent {
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly ack = signal<SubmissionAcknowledgement | null>(null);

  constructor() {
    const nav = this.router.currentNavigation();
    const state = (nav?.extras.state ?? history.state) as {
      acknowledgement?: SubmissionAcknowledgement;
    } | null;
    if (state?.acknowledgement) {
      this.ack.set(state.acknowledgement);
      // Consume one-time state so refresh does not re-show the banner.
      history.replaceState({ ...history.state, acknowledgement: undefined }, '');
    }
    void this.route.paramMap;
  }
}
