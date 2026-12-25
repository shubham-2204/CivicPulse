import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';

@Component({
  selector: 'cp-page-header',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe],
  templateUrl: './cp-page-header.component.html',
  styleUrl: './cp-page-header.component.css',
})
export class CpPageHeaderComponent {
  readonly titleKey = input.required<string>();
  readonly descriptionKey = input<string | null>(null);
}
