import {
  ApplicationInitStatus,
  inject,
  provideAppInitializer,
  provideZonelessChangeDetection,
} from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { bootstrapPreferencesAndSession } from './app.config';
import { PreferenceService } from './core/preferences/preference.service';
import { SessionService } from './core/session/session.service';

describe('app bootstrap', () => {
  it('registers provideAppInitializer instead of APP_INITIALIZER', () => {
    const source = readFileSync(join(process.cwd(), 'src/app/app.config.ts'), 'utf8');
    expect(source).toContain('provideAppInitializer');
    expect(source).not.toContain('APP_INITIALIZER');
  });

  it('applies preferences before refreshing the session', async () => {
    const order: string[] = [];
    const preferences = {
      bootstrap: () => order.push('preferences'),
    } as unknown as PreferenceService;
    const session = {
      refresh: async () => {
        order.push('session');
        return {} as Awaited<ReturnType<SessionService['refresh']>>;
      },
    } as unknown as SessionService;

    await bootstrapPreferencesAndSession(preferences, session)();
    expect(order).toEqual(['preferences', 'session']);
  });

  it('still finishes bootstrap when the session refresh fails', async () => {
    const preferences = { bootstrap: vi.fn() } as unknown as PreferenceService;
    const session = {
      refresh: vi.fn().mockRejectedValue(new Error('offline')),
    } as unknown as SessionService;

    await expect(bootstrapPreferencesAndSession(preferences, session)()).resolves.toBeUndefined();
    expect(preferences.bootstrap).toHaveBeenCalledTimes(1);
    expect(session.refresh).toHaveBeenCalledTimes(1);
  });

  it('runs the preference and session bootstrap through provideAppInitializer', async () => {
    const order: string[] = [];
    const preferences = {
      bootstrap: () => order.push('preferences'),
    };
    const session = {
      refresh: async () => {
        order.push('session');
      },
    };

    await TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        { provide: PreferenceService, useValue: preferences },
        { provide: SessionService, useValue: session },
        provideAppInitializer(() =>
          bootstrapPreferencesAndSession(inject(PreferenceService), inject(SessionService))(),
        ),
      ],
    }).compileComponents();

    await TestBed.inject(ApplicationInitStatus).donePromise;
    expect(order).toEqual(['preferences', 'session']);
  });
});
