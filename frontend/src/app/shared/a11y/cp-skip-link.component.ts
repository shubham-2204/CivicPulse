import { ChangeDetectionStrategy, Component, DOCUMENT, inject, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';

@Component({
  selector: 'cp-skip-link',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe],
  templateUrl: './cp-skip-link.component.html',
  styleUrl: './cp-skip-link.component.css',
})
export class CpSkipLinkComponent {
  private readonly document = inject(DOCUMENT);

  readonly targetId = input('main-content');

  /** With <base href="/"> a bare "#id" href resolves to "/#id" and leaves the current route. */
  skip(event: Event): void {
    const target = this.document.getElementById(this.targetId());
    if (!target) {
      return;
    }
    event.preventDefault();
    target.focus();
  }
}
