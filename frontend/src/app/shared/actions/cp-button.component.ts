import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { CpIconComponent } from '../icons/cp-icon.component';
import type { CpIconName } from '../icons/icon-registry';

export type CpButtonVariant = 'primary' | 'secondary' | 'tertiary' | 'danger';
export type CpButtonSize = 'md' | 'sm';

@Component({
  selector: 'cp-button',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CpIconComponent, TranslocoPipe],
  templateUrl: './cp-button.component.html',
  styleUrl: './cp-button.component.css',
})
export class CpButtonComponent {
  readonly variant = input<CpButtonVariant>('primary');
  readonly size = input<CpButtonSize>('md');
  readonly type = input<'button' | 'submit' | 'reset'>('button');
  readonly disabled = input(false);
  readonly busy = input(false);
  readonly icon = input<CpIconName | null>(null);
  readonly disabledReasonKey = input<string | null>(null);
  readonly disabledReasonId = input('cp-button-reason');
  readonly ariaLabel = input<string | null>(null);
}
