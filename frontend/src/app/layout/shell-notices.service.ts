import { Injectable, computed, signal } from '@angular/core';

export type ShellNoticeKind = 'signedOut' | 'sessionExpired' | 'cookiesDisabled';

export interface ShellNotice {
  kind: ShellNoticeKind;
  bodyKey: string;
  tone: 'success' | 'warning' | 'info';
}

@Injectable({ providedIn: 'root' })
export class ShellNoticesService {
  private readonly notice = signal<ShellNotice | null>(null);

  readonly active = computed(() => this.notice());

  showSignedOut(): void {
    this.notice.set({
      kind: 'signedOut',
      bodyKey: 'shell.signedOut',
      tone: 'success',
    });
  }

  showSessionExpired(): void {
    this.notice.set({
      kind: 'sessionExpired',
      bodyKey: 'shell.sessionExpired',
      tone: 'warning',
    });
  }

  showCookiesDisabled(): void {
    this.notice.set({
      kind: 'cookiesDisabled',
      bodyKey: 'shell.cookiesDisabled',
      tone: 'warning',
    });
  }

  clear(): void {
    this.notice.set(null);
  }
}
