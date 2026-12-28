import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { CpIconComponent } from '../icons/cp-icon.component';

/** Loading treatment used while a screen is waiting on data. */
@Component({
  selector: 'cp-loading-indicator',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CpIconComponent, TranslocoPipe],
  templateUrl: './cp-loading-indicator.component.html',
  styleUrl: './cp-loading-indicator.component.css',
})
export class CpLoadingIndicatorComponent {
  readonly labelKey = input('common.loading');
}
