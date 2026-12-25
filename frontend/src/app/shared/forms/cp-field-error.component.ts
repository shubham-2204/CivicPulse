import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';

@Component({
  selector: 'cp-field-error',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe],
  templateUrl: './cp-field-error.component.html',
  styleUrl: './cp-field-error.component.css',
})
export class CpFieldErrorComponent {
  readonly messageKey = input<string | null>(null);
}
