import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DOCUMENT,
  inject,
  input,
  output,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { CpIconComponent } from '../icons/cp-icon.component';
import type { CpIconName } from '../icons/icon-registry';
import type { ComplaintStatus } from '../labels/cp-status-chip.component';

@Component({
  selector: 'cp-kpi-tile',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, TranslocoPipe, CpIconComponent],
  templateUrl: './cp-kpi-tile.component.html',
  styleUrl: './cp-kpi-tile.component.css',
})
export class CpKpiTileComponent {
  private readonly transloco = inject(TranslocoService);
  private readonly document = inject(DOCUMENT);

  readonly variant = input<'static' | 'linked' | 'filter'>('static');
  readonly value = input.required<string | number>();
  readonly labelKey = input.required<string>();
  readonly unitKey = input<string | null>(null);
  readonly icon = input<CpIconName | null>(null);
  readonly statusBorder = input<ComplaintStatus | null>(null);
  readonly href = input<string | null>(null);
  readonly routerLink = input<string | unknown[] | null>(null);
  readonly queryParams = input<Record<string, string> | null>(null);
  /** In-page target id; the element should carry tabindex="-1" so it can take focus. */
  readonly fragment = input<string | null>(null);
  readonly pressed = input(false);
  readonly pressedChange = output<boolean>();

  readonly labelId = `cp-kpi-${Math.random().toString(36).slice(2, 9)}`;

  readonly accessibleName = computed(
    () => `${this.transloco.translate(this.labelKey())}, ${this.value()}`,
  );

  /** Router anchor scrolling skips a repeated same-URL fragment, so focus the target directly. */
  focusFragmentTarget(): void {
    const id = this.fragment();
    if (!id) {
      return;
    }
    setTimeout(() => {
      const target = this.document.getElementById(id);
      if (!target) {
        return;
      }
      target.scrollIntoView?.({ block: 'start' });
      target.focus({ preventScroll: true });
    });
  }
}
