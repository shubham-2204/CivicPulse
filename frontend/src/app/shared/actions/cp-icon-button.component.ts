import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { CpIconComponent } from '../icons/cp-icon.component';
import type { CpIconName } from '../icons/icon-registry';

@Component({
  selector: 'cp-icon-button',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CpIconComponent, TranslocoPipe],
  templateUrl: './cp-icon-button.component.html',
  styleUrl: './cp-icon-button.component.css',
})
export class CpIconButtonComponent {
  readonly icon = input.required<CpIconName>();
  readonly labelKey = input.required<string>();
  readonly variant = input<'ghost' | 'filled'>('ghost');
  readonly pressed = input<boolean | null>(null);
  readonly disabled = input(false);
}
