import { TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { CookieProbe } from './cookie-probe';

describe('CookieProbe (IMP-088)', () => {
  beforeEach(() => {
    document.cookie.split(';').forEach((c) => {
      const name = c.split('=')[0]?.trim();
      if (name) {
        document.cookie = `${name}=; path=/; max-age=0`;
      }
    });
    TestBed.configureTestingModule({
      providers: [provideZonelessChangeDetection(), CookieProbe],
    });
  });

  it('reports cookies disabled when XSRF-TOKEN is missing', () => {
    const probe = TestBed.inject(CookieProbe);
    expect(probe.probe()).toBe(false);
    expect(probe.cookiesEnabled()).toBe(false);
  });

  it('reports cookies enabled when XSRF-TOKEN is readable', () => {
    document.cookie = 'XSRF-TOKEN=abc; path=/';
    const probe = TestBed.inject(CookieProbe);
    expect(probe.probe()).toBe(true);
    expect(probe.cookiesEnabled()).toBe(true);
  });
});
