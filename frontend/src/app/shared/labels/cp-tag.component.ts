import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { CpIconComponent } from '../icons/cp-icon.component';
import type { CpIconName } from '../icons/icon-registry';

@Component({
  selector: 'cp-tag',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CpIconComponent, TranslocoPipe],
  templateUrl: './cp-tag.component.html',
  styleUrl: './cp-tag.component.css',
})
export class CpTagComponent {
  readonly labelKey = input.required<string>();
  readonly icon = input<CpIconName | null>(null);
}
