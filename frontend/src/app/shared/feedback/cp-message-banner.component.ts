import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { CpIconComponent } from '../icons/cp-icon.component';
import type { CpIconName } from '../icons/icon-registry';

export type CpBannerTone = 'success' | 'info' | 'warning' | 'error';

@Component({
  selector: 'cp-message-banner',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CpIconComponent, TranslocoPipe],
  template: `
    <div class="cp-banner" [attr.data-tone]="tone()" [attr.role]="role()">
      <cp-icon class="cp-banner__icon" [name]="icon()" />
      <div class="cp-banner__content">
        @if (titleKey()) {
          <strong class="cp-banner__title">{{ titleKey()! | transloco }}</strong>
        }
        <p class="cp-banner__body">{{ bodyKey() | transloco }}</p>
      </div>
      <div class="cp-banner__action"><ng-content select="[bannerAction]" /></div>
    </div>
  `,
  styles: `
    .cp-banner {
      display: flex;
      gap: var(--cp-space-3);
      align-items: flex-start;
      width: 100%;
      padding: var(--cp-space-3) var(--cp-space-4);
      border-radius: var(--cp-radius-md);
      border: var(--cp-border-width-1) solid transparent;
      border-inline-start-width: 4px;
    }
    .cp-banner[data-tone='success'] {
      background: var(--cp-color-success-bg);
      border-color: var(--cp-color-success-border);
      color: var(--cp-color-success-text);
    }
    .cp-banner[data-tone='info'] {
      background: var(--cp-color-info-bg);
      border-color: var(--cp-color-info-border);
      color: var(--cp-color-info-fg);
    }
    .cp-banner[data-tone='warning'] {
      background: var(--cp-color-warning-bg);
      border-color: var(--cp-color-warning-border);
      color: var(--cp-color-warning-text);
    }
    .cp-banner[data-tone='error'] {
      background: var(--cp-color-error-bg);
      border-color: var(--cp-color-error-border);
      color: var(--cp-color-error-text);
    }
    .cp-banner__body {
      margin: 0;
    }
    .cp-banner__title {
      display: block;
      margin-bottom: var(--cp-space-1);
    }
  `,
})
export class CpMessageBannerComponent {
  readonly tone = input<CpBannerTone>('info');
  readonly titleKey = input<string | null>(null);
  readonly bodyKey = input.required<string>();

  readonly role = computed(() => (this.tone() === 'error' ? 'alert' : 'status'));
  readonly icon = computed((): CpIconName => {
    switch (this.tone()) {
      case 'success':
        return 'check';
      case 'warning':
        return 'warning';
      case 'error':
        return 'error';
      default:
        return 'info';
    }
  });
}
