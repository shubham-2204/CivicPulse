import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { CpIconComponent } from '../icons/cp-icon.component';
import type { CpIconName } from '../icons/icon-registry';

@Component({
  selector: 'cp-empty-state',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CpIconComponent, TranslocoPipe, RouterLink],
  templateUrl: './cp-empty-state.component.html',
  styleUrl: './cp-empty-state.component.css',
})
export class CpEmptyStateComponent {
  readonly icon = input<CpIconName | null>('info');
  readonly messageKey = input.required<string>();
  readonly actionLabelKey = input<string | null>(null);
  readonly href = input<string | null>(null);
  readonly routerLink = input<string | unknown[] | null>(null);
}
