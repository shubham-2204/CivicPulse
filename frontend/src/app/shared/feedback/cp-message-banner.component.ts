import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { CpIconComponent } from '../icons/cp-icon.component';
import type { CpIconName } from '../icons/icon-registry';

export type CpBannerTone = 'success' | 'info' | 'warning' | 'error';

@Component({
  selector: 'cp-message-banner',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CpIconComponent, TranslocoPipe],
  templateUrl: './cp-message-banner.component.html',
  styleUrl: './cp-message-banner.component.css',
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
