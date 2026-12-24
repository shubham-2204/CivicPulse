import { TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { PreferenceService } from './preference.service';

describe('PreferenceService (IMP-086)', () => {
  let service: PreferenceService;
  let mediaMatches: boolean;
  let listeners: ((event: MediaQueryListEvent) => void)[];

  beforeEach(() => {
    mediaMatches = false;
    listeners = [];
    localStorage.clear();
    document.cookie.split(';').forEach((c) => {
      const name = c.split('=')[0]?.trim();
      if (name) {
        document.cookie = `${name}=; path=/; max-age=0`;
      }
    });

    Object.defineProperty(window, 'matchMedia', {
      writable: true,
      configurable: true,
      value: (query: string) => ({
        matches: mediaMatches,
        media: query,
        addEventListener: (_: string, listener: (event: MediaQueryListEvent) => void) => {
          listeners.push(listener);
        },
        removeEventListener: (_: string, listener: (event: MediaQueryListEvent) => void) => {
          listeners = listeners.filter((l) => l !== listener);
        },
        dispatchEvent: () => false,
      }),
    });

    TestBed.configureTestingModule({
      providers: [provideZonelessChangeDetection(), PreferenceService],
    });
    service = TestBed.inject(PreferenceService);
  });

  it('restores text size from localStorage', () => {
    localStorage.setItem('cp_text_size', 'large');
    service.bootstrap();
    expect(service.textSize()).toBe('large');
    expect(document.documentElement.getAttribute('data-text-size')).toBe('large');
  });

  it('follows system theme when theme is system', () => {
    mediaMatches = true;
    service.setTheme('system');
    expect(service.effectiveTheme()).toBe('dark');
    expect(document.documentElement.getAttribute('data-theme')).toBe('dark');

    mediaMatches = false;
    listeners.forEach((l) => l({ matches: false } as MediaQueryListEvent));
    expect(service.effectiveTheme()).toBe('light');
  });

  it('reads allow-listed language cookie', () => {
    document.cookie = 'cp_lang=hi; path=/';
    service.bootstrap();
    expect(service.language()).toBe('hi');
    expect(document.documentElement.lang).toBe('hi');
  });

  it('exposes preference signals as read-only', () => {
    expect('set' in service.language).toBe(false);
    expect('set' in service.theme).toBe(false);
    expect('set' in service.textSize).toBe(false);
    expect('set' in service.effectiveTheme).toBe(false);
  });
});
