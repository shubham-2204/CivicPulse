import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ApiClient } from './api-client';
import { CookieProbe } from './cookie-probe';
import type { SessionLimitsView, SessionUserView, SessionView } from './contracts/session';
import { PreferenceService, type AppLanguage, type AppTheme } from './preference.service';

@Injectable({ providedIn: 'root' })
export class SessionService {
  private readonly api = inject(ApiClient);
  private readonly preferences = inject(PreferenceService);
  private readonly cookieProbe = inject(CookieProbe);

  private readonly session = signal<SessionView | null>(null);

  readonly authenticated = computed(() => this.session()?.authenticated === true);
  readonly sessionExpired = computed(() => this.session()?.sessionExpired === true);
  readonly user = computed<SessionUserView | null>(() => this.session()?.user ?? null);
  readonly limits = computed<SessionLimitsView | null>(() => this.session()?.limits ?? null);
  readonly maps = computed(() => this.session()?.maps ?? null);
  readonly demo = computed(() => this.session()?.demo ?? null);
  readonly city = computed(() => this.session()?.city ?? null);
  readonly landingPath = computed(() => this.session()?.user?.landingPath ?? '/');

  async refresh(): Promise<SessionView> {
    const view = await firstValueFrom(this.api.getSession());
    this.session.set(view);
    this.cookieProbe.probe();
    this.applyPreferences(view);
    return view;
  }

  clear(): void {
    this.session.set(null);
  }

  private applyPreferences(view: SessionView): void {
    const language = view.preferences.language;
    const theme = view.preferences.theme;
    if (language === 'en' || language === 'hi') {
      this.preferences.setLanguage(language as AppLanguage);
    }
    if (theme === 'light' || theme === 'dark' || theme === 'system') {
      this.preferences.setTheme(theme as AppTheme);
    }
  }
}
