import { Injectable, signal } from '@angular/core';

/** Detects whether script can read the XSRF-TOKEN cookie. */
@Injectable({ providedIn: 'root' })
export class CookieProbe {
  readonly cookiesEnabled = signal(true);

  /** Call after the session bootstrap has set XSRF-TOKEN. */
  probe(): boolean {
    const readable = this.canRead('XSRF-TOKEN');
    this.cookiesEnabled.set(readable);
    return readable;
  }

  canRead(name: string): boolean {
    if (typeof document === 'undefined') {
      return false;
    }
    const prefix = `${name}=`;
    return document.cookie.split(';').some((part) => part.trim().startsWith(prefix));
  }
}
