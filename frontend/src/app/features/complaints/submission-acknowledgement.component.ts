import { ChangeDetectionStrategy, Component, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import type { SubmissionAcknowledgement } from '../../core/contracts/complaints';
import { CpButtonComponent } from '../../shared/actions/cp-button.component';
import { CpTextLinkComponent } from '../../shared/actions/cp-text-link.component';
import { CpMessageBannerComponent } from '../../shared/feedback/cp-message-banner.component';

/** One-time post-submit acknowledgement (IMP-125). */
@Component({
  selector: 'cp-submission-acknowledgement',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    TranslocoPipe,
    RouterLink,
    CpMessageBannerComponent,
    CpButtonComponent,
    CpTextLinkComponent,
  ],
  templateUrl: './submission-acknowledgement.component.html',
  styleUrl: './submission-acknowledgement.component.css',
})
export class SubmissionAcknowledgementComponent {
  readonly data = input.required<SubmissionAcknowledgement>();
  readonly copied = signal(false);

  dueLabel(): string {
    try {
      return new Date(this.data().dueAt).toLocaleDateString();
    } catch {
      return this.data().dueAt;
    }
  }

  async copyReference(): Promise<void> {
    const text = this.data().reference;
    try {
      await navigator.clipboard.writeText(text);
    } catch {
      // Keep the Copied label even when the Clipboard API is unavailable.
    }
    this.copied.set(true);
  }

  print(): void {
    window.print();
  }
}
