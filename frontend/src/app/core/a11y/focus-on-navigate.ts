import { LiveAnnouncer } from '@angular/cdk/a11y';
import { DestroyRef, Injectable, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Title } from '@angular/platform-browser';
import { NavigationEnd, Router } from '@angular/router';
import { TranslocoService } from '@jsverse/transloco';
import { filter } from 'rxjs';

/** Moves focus to main h1 and updates document title after navigation (TRD §21). */
@Injectable({ providedIn: 'root' })
export class FocusOnNavigate {
  private readonly router = inject(Router);
  private readonly title = inject(Title);
  private readonly transloco = inject(TranslocoService);
  private readonly liveAnnouncer = inject(LiveAnnouncer);
  private readonly destroyRef = inject(DestroyRef);

  start(): void {
    this.router.events
      .pipe(
        filter((event) => event instanceof NavigationEnd),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(() => {
        queueMicrotask(() => {
          const heading = document.querySelector<HTMLElement>('main h1');
          if (!heading) {
            return;
          }
          if (!heading.hasAttribute('tabindex')) {
            heading.setAttribute('tabindex', '-1');
          }
          heading.focus({ preventScroll: false });
          const text = heading.textContent?.trim();
          if (!text) {
            return;
          }
          const brand = this.transloco.translate('app.name');
          this.title.setTitle(text === brand ? brand : `${text} · ${brand}`);
          void this.liveAnnouncer.announce(text, 'polite');
        });
      });
  }
}
