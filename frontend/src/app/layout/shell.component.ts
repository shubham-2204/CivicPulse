import { A11yModule } from '@angular/cdk/a11y';
import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  computed,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { NavigationEnd, Router, RouterLink, RouterOutlet } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { filter, firstValueFrom, map, startWith } from 'rxjs';
import { ApiClient } from '../core/api/api-client';
import { inlineErrorContext } from '../core/interceptors/problem.interceptor';
import { resolveSafePath } from '../core/navigation/safe-path';
import { CookieProbe } from '../core/preferences/cookie-probe';
import {
  PreferenceService,
  type AppLanguage,
  type TextSize,
} from '../core/preferences/preference.service';
import { SessionService } from '../core/session/session.service';
import { CpButtonComponent } from '../shared/actions/cp-button.component';
import { CpIconButtonComponent } from '../shared/actions/cp-icon-button.component';
import { CpMessageBannerComponent } from '../shared/feedback/cp-message-banner.component';
import { CpIconComponent } from '../shared/icons/cp-icon.component';
import { isNavEntryCurrent, navItemsFor, type ShellNavItem, type ShellRole } from './shell-nav';
import { ShellNoticesService } from './shell-notices.service';

@Component({
  selector: 'cp-shell',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    A11yModule,
    FormsModule,
    RouterOutlet,
    RouterLink,
    TranslocoPipe,
    CpButtonComponent,
    CpIconButtonComponent,
    CpIconComponent,
    CpMessageBannerComponent,
  ],
  templateUrl: './shell.component.html',
  styleUrl: './shell.component.css',
})
export class ShellComponent {
  private readonly session = inject(SessionService);
  private readonly preferences = inject(PreferenceService);
  private readonly notices = inject(ShellNoticesService);
  private readonly cookies = inject(CookieProbe);
  private readonly api = inject(ApiClient);
  private readonly router = inject(Router);

  private readonly menuButton = viewChild<ElementRef<HTMLButtonElement>>('menuButton');

  readonly drawerOpen = signal(false);
  readonly trackReference = signal('');

  readonly authenticated = this.session.authenticated;
  readonly user = this.session.user;
  readonly notice = this.notices.active;
  readonly language = this.preferences.language;
  readonly effectiveTheme = this.preferences.effectiveTheme;
  readonly textSize = this.preferences.textSize;

  private readonly url = toSignal(
    this.router.events.pipe(
      filter((event): event is NavigationEnd => event instanceof NavigationEnd),
      map((event) => event.urlAfterRedirects),
      startWith(this.router.url),
    ),
    { initialValue: this.router.url },
  );

  readonly role = computed((): ShellRole | null => {
    if (!this.authenticated()) {
      return null;
    }
    const role = this.user()?.role;
    if (role === 'CITIZEN' || role === 'OFFICER' || role === 'ADMINISTRATOR') {
      return role;
    }
    return null;
  });

  readonly navItems = computed(() => navItemsFor(this.role()));

  readonly brandLink = computed(() =>
    this.authenticated() ? resolveSafePath(this.session.landingPath()) : '/',
  );

  readonly roleLabelKey = computed(() => {
    switch (this.role()) {
      case 'CITIZEN':
        return 'role.CITIZEN';
      case 'OFFICER':
        return 'role.OFFICER';
      case 'ADMINISTRATOR':
        return 'role.ADMINISTRATOR';
      default:
        return 'role.CITIZEN';
    }
  });

  constructor() {
    this.router.events
      .pipe(
        filter((event) => event instanceof NavigationEnd),
        takeUntilDestroyed(),
      )
      .subscribe((event) => {
        this.drawerOpen.set(false);
        const nav = event as NavigationEnd;
        if (nav.urlAfterRedirects.includes('expired=1')) {
          this.notices.showSessionExpired();
        }
        const path = nav.urlAfterRedirects.split('?')[0] ?? '';
        if (!this.cookies.cookiesEnabled() && (path === '/sign-in' || path === '/register')) {
          this.notices.showCookiesDisabled();
        }
      });
  }

  isCurrent(item: ShellNavItem): boolean {
    return isNavEntryCurrent(item, this.url());
  }

  /** Split AF-06 in-page hashes so Angular can scroll to the Home sections. */
  navLink(path: string | null): string {
    if (!path) {
      return '/';
    }
    const hash = path.indexOf('#');
    if (hash < 0) {
      return path;
    }
    return path.slice(0, hash) || '/';
  }

  navFragment(path: string | null): string | undefined {
    if (!path) {
      return undefined;
    }
    const hash = path.indexOf('#');
    return hash < 0 ? undefined : path.slice(hash + 1);
  }

  setLanguage(lang: AppLanguage): void {
    this.preferences.setLanguage(lang, { persistCookie: true });
    if (this.authenticated()) {
      void this.syncPreferences({ language: lang });
    }
  }

  toggleTheme(): void {
    const next = this.effectiveTheme() === 'dark' ? 'light' : 'dark';
    this.preferences.setTheme(next, { persistCookie: true });
    if (this.authenticated()) {
      void this.syncPreferences({ theme: next });
    }
  }

  private async syncPreferences(body: {
    language?: AppLanguage;
    theme?: 'light' | 'dark';
  }): Promise<void> {
    try {
      await firstValueFrom(this.api.setPreferences(body, inlineErrorContext()));
    } catch {
      // The client preference is already applied; a failed sync stays on this page.
    }
  }

  setTextSize(size: TextSize): void {
    this.preferences.setTextSize(size);
  }

  openDrawer(): void {
    this.drawerOpen.set(true);
  }

  closeDrawer(): void {
    this.drawerOpen.set(false);
    queueMicrotask(() => this.menuButton()?.nativeElement.focus());
  }

  goSignIn(): void {
    void this.router.navigateByUrl('/sign-in');
  }

  goRegister(): void {
    void this.router.navigateByUrl('/register');
  }

  async signOut(): Promise<void> {
    try {
      await firstValueFrom(this.api.logout());
    } catch {
      // Idempotent sign-out — clear local state either way.
    }
    this.session.clear();
    this.notices.showSignedOut();
    this.closeDrawer();
    await this.router.navigateByUrl('/sign-in');
  }

  async onNavAction(action: 'sign-out' | undefined): Promise<void> {
    if (action === 'sign-out') {
      await this.signOut();
    }
  }

  track(): void {
    const reference = this.trackReference().trim();
    if (!reference) {
      void this.router.navigateByUrl('/track');
      return;
    }
    void this.router.navigate(['/track', reference]);
  }
}
