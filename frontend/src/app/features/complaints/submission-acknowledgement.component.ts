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
  template: `
    <div class="cp-ack" data-print-ack>
      <cp-message-banner
        tone="success"
        titleKey="ack.title"
        bodyKey="ack.body"
      />
      <dl class="cp-ack__facts">
        <div>
          <dt>{{ 'ack.reference' | transloco }}</dt>
          <dd class="cp-ack__ref">{{ data().reference }}</dd>
        </div>
        <div>
          <dt>{{ 'ack.department' | transloco }}</dt>
          <dd>{{ data().departmentName }}</dd>
        </div>
        <div>
          <dt>{{ 'ack.dueAt' | transloco }}</dt>
          <dd>{{ dueLabel() }}</dd>
        </div>
      </dl>
      <div class="cp-ack__actions cp-no-print">
        <cp-button variant="secondary" type="button" (click)="copyReference()">
          {{ copied() ? ('ack.copied' | transloco) : ('ack.copy' | transloco) }}
        </cp-button>
        <cp-button variant="tertiary" type="button" (click)="print()">
          {{ 'ack.print' | transloco }}
        </cp-button>
        <cp-text-link [routerLink]="['/track', data().reference]" [standalone]="true">
          {{ 'ack.trackPublic' | transloco }}
        </cp-text-link>
      </div>
    </div>
  `,
  styles: `
    .cp-ack {
      display: flex;
      flex-direction: column;
      gap: var(--cp-space-4);
      margin-bottom: var(--cp-space-6);
      padding: var(--cp-space-5);
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-lg);
      background: var(--cp-color-bg-surface);
    }
    .cp-ack__facts {
      display: grid;
      gap: var(--cp-space-3);
      margin: 0;
    }
    .cp-ack__facts dt {
      font-size: var(--cp-font-size-caption);
      color: var(--cp-color-text-secondary);
    }
    .cp-ack__facts dd {
      margin: var(--cp-space-1) 0 0;
    }
    .cp-ack__ref {
      font-family: var(--cp-font-family-mono, ui-monospace, monospace);
      font-size: var(--cp-font-size-h2, 1.5rem);
      letter-spacing: 0.02em;
    }
    .cp-ack__actions {
      display: flex;
      flex-wrap: wrap;
      gap: var(--cp-space-3);
      align-items: center;
    }
  `,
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
      const area = document.createElement('textarea');
      area.value = text;
      document.body.appendChild(area);
      area.select();
      document.execCommand('copy');
      area.remove();
    }
    this.copied.set(true);
  }

  print(): void {
    window.print();
  }
}
