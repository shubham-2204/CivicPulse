import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';

@Component({
  selector: 'cp-radio',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe],
  templateUrl: './cp-radio.component.html',
  styleUrl: './cp-radio.component.css',
})
export class CpRadioComponent {
  readonly controlId = input.required<string>();
  readonly name = input.required<string>();
  readonly value = input.required<string>();
  readonly labelKey = input.required<string>();
  readonly checked = input(false);
  readonly disabled = input(false);
  readonly selected = input<(value: string) => void>(() => undefined);

  onSelect(): void {
    this.selected()(this.value());
  }
}
