import { Injectable, inject, signal } from '@angular/core';
import { TranslocoService } from '@jsverse/transloco';

export type AppLanguage = 'en' | 'hi';
export type AppTheme = 'light' | 'dark' | 'system';
export type TextSize = 'small' | 'normal' | 'large';

const LANG_COOKIE = 'cp_lang';
const THEME_COOKIE = 'cp_theme';
const TEXT_SIZE_KEY = 'cp_text_size';

@Injectable({ providedIn: 'root' })
export class PreferenceService {
  private readonly transloco = inject(TranslocoService, { optional: true });
  private mediaQuery: MediaQueryList | null = null;
  private mediaListener: ((event: MediaQueryListEvent) => void) | null = null;

  private readonly languageState = signal<AppLanguage>('en');
  private readonly themeState = signal<AppTheme>('system');
  private readonly textSizeState = signal<TextSize>('normal');
  private readonly effectiveThemeState = signal<'light' | 'dark'>('light');

  readonly language = this.languageState.asReadonly();
  readonly theme = this.themeState.asReadonly();
  readonly textSize = this.textSizeState.asReadonly();
  readonly effectiveTheme = this.effectiveThemeState.asReadonly();

  /** Apply cookies / localStorage / defaults to the document root. */
  bootstrap(): void {
    const lang = this.readAllowListedCookie(LANG_COOKIE, ['en', 'hi'] as const) ?? 'en';
    const theme =
      this.readAllowListedCookie(THEME_COOKIE, ['light', 'dark', 'system'] as const) ?? 'system';
    const stored = this.readLocalStorage(TEXT_SIZE_KEY);
    const textSize =
      stored === 'small' || stored === 'normal' || stored === 'large' ? stored : 'normal';

    this.setLanguage(lang, { persistCookie: false });
    this.setTheme(theme, { persistCookie: false });
    this.setTextSize(textSize, { persist: false });
  }

  setLanguage(language: AppLanguage, options: { persistCookie?: boolean } = {}): void {
    this.languageState.set(language);
    document.documentElement.lang = language;
    this.transloco?.setActiveLang(language);
    if (options.persistCookie) {
      // Server owns durable cookies via API-06; client only mirrors for SPA-only refresh.
      this.writeCookie(LANG_COOKIE, language);
    }
  }

  setTheme(theme: AppTheme, options: { persistCookie?: boolean } = {}): void {
    this.themeState.set(theme);
    this.detachMediaListener();

    if (theme === 'system') {
      this.attachMediaListener();
      this.applyEffectiveTheme(this.resolveSystemTheme());
    } else {
      this.applyEffectiveTheme(theme);
    }

    if (options.persistCookie) {
      this.writeCookie(THEME_COOKIE, theme);
    }
  }

  setTextSize(size: TextSize, options: { persist?: boolean } = {}): void {
    this.textSizeState.set(size);
    document.documentElement.setAttribute('data-text-size', size);
    if (options.persist !== false) {
      try {
        localStorage.setItem(TEXT_SIZE_KEY, size);
      } catch {
        // Private mode / blocked storage — preference stays in-memory for this session.
      }
    }
  }

  private applyEffectiveTheme(theme: 'light' | 'dark'): void {
    this.effectiveThemeState.set(theme);
    document.documentElement.setAttribute('data-theme', theme);
  }

  private resolveSystemTheme(): 'light' | 'dark' {
    if (typeof window === 'undefined' || typeof window.matchMedia !== 'function') {
      return 'light';
    }
    return window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
  }

  private attachMediaListener(): void {
    if (typeof window === 'undefined' || typeof window.matchMedia !== 'function') {
      return;
    }
    this.mediaQuery = window.matchMedia('(prefers-color-scheme: dark)');
    this.mediaListener = () => this.applyEffectiveTheme(this.resolveSystemTheme());
    this.mediaQuery.addEventListener('change', this.mediaListener);
  }

  private detachMediaListener(): void {
    if (this.mediaQuery && this.mediaListener) {
      this.mediaQuery.removeEventListener('change', this.mediaListener);
    }
    this.mediaQuery = null;
    this.mediaListener = null;
  }

  private readAllowListedCookie<T extends string>(name: string, allow: readonly T[]): T | null {
    const raw = this.readCookie(name);
    if (raw === null) {
      return null;
    }
    return (allow as readonly string[]).includes(raw) ? (raw as T) : null;
  }

  private readCookie(name: string): string | null {
    if (typeof document === 'undefined') {
      return null;
    }
    const prefix = `${name}=`;
    for (const part of document.cookie.split(';')) {
      const trimmed = part.trim();
      if (trimmed.startsWith(prefix)) {
        return decodeURIComponent(trimmed.slice(prefix.length));
      }
    }
    return null;
  }

  private writeCookie(name: string, value: string): void {
    if (typeof document === 'undefined') {
      return;
    }
    document.cookie = `${name}=${encodeURIComponent(value)}; path=/; max-age=31536000; samesite=lax`;
  }

  private readLocalStorage(key: string): string | null {
    try {
      return localStorage.getItem(key);
    } catch {
      return null;
    }
  }
}
