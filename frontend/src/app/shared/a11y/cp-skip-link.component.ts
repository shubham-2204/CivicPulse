import { ChangeDetectionStrategy, Component, DOCUMENT, inject, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';

@Component({
  selector: 'cp-skip-link',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe],
  template: `
    <a class="cp-skip-link" [attr.href]="'#' + targetId()" (click)="skip($event)">{{
      'shell.skipToContent' | transloco
    }}</a>
  `,
  styles: `
    .cp-skip-link {
      position: absolute;
      left: var(--cp-space-4);
      top: 0;
      z-index: var(--cp-z-skip);
      transform: translateY(-120%);
      padding: var(--cp-space-2) var(--cp-space-4);
      background: var(--cp-color-primary);
      color: var(--cp-color-text-on-primary);
      border-radius: 0 0 var(--cp-radius-md) var(--cp-radius-md);
      text-decoration: none;
      font-weight: var(--cp-font-weight-semibold);
    }
    .cp-skip-link:focus {
      transform: translateY(0);
      outline: var(--cp-border-width-focus) solid var(--cp-color-focus-ring);
      outline-offset: var(--cp-focus-offset);
    }
  `,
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
