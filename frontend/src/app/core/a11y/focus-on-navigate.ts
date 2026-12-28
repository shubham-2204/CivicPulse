import { LiveAnnouncer } from '@angular/cdk/a11y';
import {
  afterNextRender,
  type AfterRenderRef,
  DestroyRef,
  Injectable,
  Injector,
  inject,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Title } from '@angular/platform-browser';
import { NavigationEnd, Router } from '@angular/router';
import { TranslocoService } from '@jsverse/transloco';
import {
  catchError,
  defaultIfEmpty,
  distinctUntilChanged,
  filter,
  map,
  type Observable,
  of,
  switchMap,
  take,
  tap,
} from 'rxjs';

interface PageHeading {
  element: HTMLElement;
  text: string;
  isFocusable: boolean;
}

function extractPathname(url: string): string {
  return url.split(/[?#]/, 1)[0];
}

function readPageHeading(): PageHeading | null {
  const element = document.querySelector<HTMLElement>('main h1');
  const text = element?.textContent?.trim();
  if (!element || !text) {
    return null;
  }
  return { element, text, isFocusable: element.hasAttribute('tabindex') };
}

/** Moves focus to main h1, updates the document title and announces it after route path changes. */
@Injectable({ providedIn: 'root' })
export class FocusOnNavigate {
  private readonly router = inject(Router);
  private readonly title = inject(Title);
  private readonly transloco = inject(TranslocoService);
  private readonly liveAnnouncer = inject(LiveAnnouncer);
  private readonly destroyRef = inject(DestroyRef);
  private readonly injector = inject(Injector);

  private pendingRender: AfterRenderRef | null = null;

  start(): void {
    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        map((event) => extractPathname(event.urlAfterRedirects)),
        distinctUntilChanged(),
        tap(() => this.cancelPendingRender()),
        switchMap(() => this.waitForTranslations()),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(() => this.scheduleRouteFeedback());
  }

  private waitForTranslations(): Observable<unknown> {
    return this.transloco.load(this.transloco.getActiveLang()).pipe(
      take(1),
      catchError(() => of(null)),
      defaultIfEmpty(null),
    );
  }

  private scheduleRouteFeedback(): void {
    this.pendingRender = afterNextRender(
      {
        earlyRead: readPageHeading,
        write: (heading) => {
          this.pendingRender = null;
          this.applyRouteFeedback(heading);
        },
      },
      { injector: this.injector },
    );
  }

  private cancelPendingRender(): void {
    this.pendingRender?.destroy();
    this.pendingRender = null;
  }

  private applyRouteFeedback(heading: PageHeading | null): void {
    const brand = this.transloco.translate('app.name');
    if (!heading) {
      this.title.setTitle(brand);
      // An empty announcement also cancels any announcement still pending.
      void this.liveAnnouncer.announce('', 'polite');
      return;
    }
    this.focusHeading(heading);
    this.title.setTitle(heading.text === brand ? brand : `${heading.text} · ${brand}`);
    void this.liveAnnouncer.announce(heading.text, 'polite');
  }

  private focusHeading({ element, isFocusable }: PageHeading): void {
    if (!isFocusable) {
      element.setAttribute('tabindex', '-1');
    }
    element.focus({ preventScroll: false });
  }
}
