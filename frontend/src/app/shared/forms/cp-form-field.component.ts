import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';

@Component({
  selector: 'cp-form-field',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe],
  templateUrl: './cp-form-field.component.html',
  styleUrl: './cp-form-field.component.css',
})
export class CpFormFieldComponent {
  readonly labelKey = input.required<string>();
  readonly controlId = input.required<string>();
  readonly required = input(false);
  readonly hintKey = input<string | null>(null);
  readonly errorKey = input<string | null>(null);
  readonly errorText = input<string | null>(null);
  readonly counterText = input<string | null>(null);

  readonly hintId = computed(() => `${this.controlId()}-hint`);
  readonly errorId = computed(() => `${this.controlId()}-error`);

  describedBy(): string | null {
    const parts: string[] = [];
    if (this.hintKey() || this.counterText()) {
      parts.push(this.hintId());
    }
    if (this.errorText() || this.errorKey()) {
      parts.push(this.errorId());
    }
    return parts.length ? parts.join(' ') : null;
  }
}
