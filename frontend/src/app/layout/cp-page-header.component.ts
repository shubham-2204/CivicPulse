import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';

@Component({
  selector: 'cp-page-header',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe],
  template: `
    <header class="cp-page-header">
      <div class="cp-page-header__text">
        <h1 class="cp-page-header__title" tabindex="-1">{{ titleKey() | transloco }}</h1>
        @if (descriptionKey()) {
          <p class="cp-page-header__desc">{{ descriptionKey()! | transloco }}</p>
        }
      </div>
      <div class="cp-page-header__actions"><ng-content select="[pageActions]" /></div>
    </header>
  `,
  styles: `
    .cp-page-header {
      display: flex;
      flex-wrap: wrap;
      justify-content: space-between;
      gap: var(--cp-space-4);
      margin-bottom: var(--cp-space-6);
    }
    .cp-page-header__title {
      margin: 0;
      font-size: var(--cp-font-size-h1);
      line-height: var(--cp-line-height-h1);
    }
    .cp-page-header__title:focus {
      outline: none;
    }
    .cp-page-header__desc {
      margin: var(--cp-space-2) 0 0;
      color: var(--cp-color-text-secondary);
    }
    .cp-page-header__actions {
      display: flex;
      flex-wrap: wrap;
      gap: var(--cp-space-3);
      align-items: center;
    }
  `,
})
export class CpPageHeaderComponent {
  readonly titleKey = input.required<string>();
  readonly descriptionKey = input<string | null>(null);
}
