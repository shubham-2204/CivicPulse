import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';

@Component({
  selector: 'cp-card',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, TranslocoPipe],
  template: `
    @if (variant() === 'interactive' && routerLink(); as link) {
      <a
        class="cp-card cp-card--interactive"
        [class.cp-card--selected]="selected()"
        [routerLink]="link"
      >
        @if (headingKey()) {
          <h3 class="cp-card__title">{{ headingKey()! | transloco }}</h3>
        }
        <ng-content />
      </a>
    } @else if (variant() === 'interactive' && href()) {
      <a
        class="cp-card cp-card--interactive"
        [class.cp-card--selected]="selected()"
        [attr.href]="href()"
      >
        @if (headingKey()) {
          <h3 class="cp-card__title">{{ headingKey()! | transloco }}</h3>
        }
        <ng-content />
      </a>
    } @else {
      <div class="cp-card" [class.cp-card--selected]="selected()">
        @if (headingKey()) {
          <header class="cp-card__header">
            <h3 class="cp-card__title">{{ headingKey()! | transloco }}</h3>
            <div class="cp-card__action"><ng-content select="[cardAction]" /></div>
          </header>
        }
        <div class="cp-card__body"><ng-content /></div>
      </div>
    }
  `,
  styles: `
    :host {
      display: block;
    }
    .cp-card {
      display: block;
      background: var(--cp-color-bg-surface);
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-md);
      padding: var(--cp-space-4);
      color: inherit;
      text-decoration: none;
    }
    .cp-card--selected {
      border-width: var(--cp-border-width-2);
      border-color: var(--cp-color-primary);
    }
    .cp-card--interactive:hover {
      box-shadow: var(--cp-shadow-1, 0 1px 2px rgba(0, 0, 0, 0.08));
    }
    .cp-card--interactive:focus-visible {
      outline: var(--cp-border-width-focus) solid var(--cp-color-focus-ring);
      outline-offset: var(--cp-focus-offset);
    }
    .cp-card__header {
      display: flex;
      align-items: flex-start;
      justify-content: space-between;
      gap: var(--cp-space-3);
      margin-bottom: var(--cp-space-3);
    }
    .cp-card__title {
      margin: 0 0 var(--cp-space-3);
      font-size: var(--cp-font-size-h3);
      line-height: var(--cp-line-height-h3);
    }
  `,
})
export class CpCardComponent {
  readonly variant = input<'plain' | 'interactive'>('plain');
  readonly selected = input(false);
  readonly headingKey = input<string | null>(null);
  readonly href = input<string | null>(null);
  readonly routerLink = input<string | unknown[] | null>(null);
}
