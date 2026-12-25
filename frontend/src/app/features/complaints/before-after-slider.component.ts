import { ChangeDetectionStrategy, Component, input, signal } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';

/** C-34 before/after evidence comparison (IMP-127). */
@Component({
  selector: 'cp-before-after-slider',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe],
  templateUrl: './before-after-slider.component.html',
  styleUrl: './before-after-slider.component.css',
})
export class BeforeAfterSliderComponent {
  readonly beforeUrl = input.required<string>();
  readonly afterUrl = input.required<string>();

  readonly position = signal(50);

  onInput(event: Event): void {
    const value = Number((event.target as HTMLInputElement).value);
    this.position.set(Number.isFinite(value) ? value : 50);
  }
}
