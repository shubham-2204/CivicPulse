import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'cp-text-link',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, NgTemplateOutlet],
  template: `
    <!-- Angular projects default content into one <ng-content> only, so both branches share it. -->
    <ng-template #label><ng-content /></ng-template>
    @if (routerLink(); as link) {
      <a class="cp-text-link" [class.cp-text-link--standalone]="standalone()" [routerLink]="link">
        <ng-container [ngTemplateOutlet]="label" />
      </a>
    } @else {
      <a
        class="cp-text-link"
        [class.cp-text-link--standalone]="standalone()"
        [attr.href]="href()"
        [attr.download]="download() || null"
        [attr.target]="external() ? '_blank' : null"
        [attr.rel]="external() ? 'noopener noreferrer' : null"
      >
        <ng-container [ngTemplateOutlet]="label" />
      </a>
    }
  `,
  styles: `
    .cp-text-link {
      color: var(--cp-color-text-link);
      text-decoration: underline;
      text-underline-offset: 0.15em;
    }
    .cp-text-link:hover {
      text-decoration-thickness: 2px;
    }
    .cp-text-link:focus-visible {
      outline: var(--cp-border-width-focus) solid var(--cp-color-focus-ring);
      outline-offset: var(--cp-focus-offset);
    }
    .cp-text-link--standalone {
      display: inline-flex;
      align-items: center;
      min-height: var(--cp-touch-target);
    }
  `,
})
export class CpTextLinkComponent {
  readonly routerLink = input<string | unknown[] | null>(null);
  readonly href = input<string | null>(null);
  readonly external = input(false);
  readonly download = input<string | boolean | null>(null);
  readonly standalone = input(false);
}
