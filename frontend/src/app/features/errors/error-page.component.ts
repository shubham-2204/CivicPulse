import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { map } from 'rxjs';
import { CpButtonComponent } from '../../shared/actions/cp-button.component';
import { CpTextLinkComponent } from '../../shared/actions/cp-text-link.component';
import { CpIconComponent } from '../../shared/icons/cp-icon.component';
import { errorPageSpec } from './error-page.kinds';

/** SCR-17 — ten situations; 401 is never a page (IMP-098). */
@Component({
  selector: 'cp-error-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoPipe, CpIconComponent, CpButtonComponent, CpTextLinkComponent],
  template: `
    <article class="cp-error-page" [attr.data-tone]="spec().tone">
      <div class="cp-error-page__icon" aria-hidden="true">
        <cp-icon [name]="spec().icon" size="lg" />
      </div>
      <h1 tabindex="-1">{{ spec().titleKey | transloco }}</h1>
      <p>{{ spec().detailKey | transloco }}</p>
      @if (spec().action === 'reload') {
        <cp-button variant="primary" (click)="reload()">{{
          'errors.page.reload' | transloco
        }}</cp-button>
      } @else if (spec().action === 'home') {
        <cp-text-link [routerLink]="'/'" [standalone]="true">{{
          'errors.page.home' | transloco
        }}</cp-text-link>
      }
    </article>
  `,
  styles: `
    .cp-error-page {
      max-width: 32rem;
      margin: var(--cp-space-8) auto;
      padding: var(--cp-space-6);
      border: var(--cp-border-width-1) solid var(--cp-color-border-subtle);
      border-radius: var(--cp-radius-lg);
      background: var(--cp-color-bg-surface);
      text-align: center;
    }
    .cp-error-page__icon {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: 3rem;
      height: 3rem;
      margin-bottom: var(--cp-space-4);
      border-radius: 50%;
      background: var(--cp-color-info-bg);
      color: var(--cp-color-info-fg);
    }
    .cp-error-page[data-tone='warning'] .cp-error-page__icon {
      background: var(--cp-color-warning-bg);
      color: var(--cp-color-warning-fg);
    }
    .cp-error-page[data-tone='error'] .cp-error-page__icon {
      background: var(--cp-color-error-bg);
      color: var(--cp-color-error-fg);
    }
    h1 {
      margin: 0 0 var(--cp-space-3);
      font-size: var(--cp-font-size-h1);
    }
    h1:focus {
      outline: none;
    }
    p {
      margin: 0 0 var(--cp-space-6);
      color: var(--cp-color-text-secondary);
    }
  `,
})
export class ErrorPageComponent {
  private readonly route = inject(ActivatedRoute);

  private readonly kind = toSignal(
    this.route.paramMap.pipe(
      map(
        (params) =>
          params.get('kind') ??
          (this.route.snapshot.data['kind'] as string | undefined) ??
          'page-not-found',
      ),
    ),
    { initialValue: 'page-not-found' },
  );

  readonly spec = computed(() => errorPageSpec(this.kind()));

  reload(): void {
    globalThis.location.reload();
  }
}
