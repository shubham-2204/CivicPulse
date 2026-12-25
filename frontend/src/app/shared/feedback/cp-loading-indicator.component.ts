import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { CpIconComponent } from '../icons/cp-icon.component';

/** DA-07 recommended treatment while AF-05 remains open. */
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
