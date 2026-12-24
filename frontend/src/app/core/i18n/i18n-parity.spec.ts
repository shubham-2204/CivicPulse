import { readdirSync, readFileSync } from 'node:fs';
import { extname, join, resolve } from 'node:path';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideTransloco, TRANSLOCO_LOADER, TranslocoService } from '@jsverse/transloco';
import { of } from 'rxjs';
import en from '../../../assets/i18n/en.json';
import hi from '../../../assets/i18n/hi.json';
import { CATALOGUE_ERROR_CODES, CATEGORY_CODES, DEPARTMENT_CODES } from './catalogue-codes';

function flatten(obj: unknown, prefix = ''): Record<string, string> {
  if (obj === null || typeof obj !== 'object') {
    return { [prefix]: String(obj) };
  }
  const out: Record<string, string> = {};
  for (const [key, value] of Object.entries(obj as Record<string, unknown>)) {
    const next = prefix ? `${prefix}.${key}` : key;
    if (value !== null && typeof value === 'object') {
      Object.assign(out, flatten(value, next));
    } else {
      out[next] = String(value ?? '');
    }
  }
  return out;
}

function interpolationTokens(value: string): string[] {
  return [...value.matchAll(/\{\{\s*([a-zA-Z0-9_]+)\s*\}\}/g)].map((m) => m[1]!).sort();
}

function walkAppSourceFiles(dir: string): string[] {
  const results: string[] = [];
  for (const entry of readdirSync(dir, { withFileTypes: true })) {
    const full = join(dir, entry.name);
    if (entry.isDirectory()) {
      results.push(...walkAppSourceFiles(full));
    } else if (
      ['.ts', '.html', '.css'].includes(extname(entry.name)) &&
      !entry.name.endsWith('.spec.ts')
    ) {
      results.push(full);
    }
  }
  return results;
}

describe('i18n parity and Hindi completion (IMP-087, G-08, G-10, DBO-07)', () => {
  const enFlat = flatten(en);
  const hiFlat = flatten(hi);

  it('has matching key sets for en and hi', () => {
    expect(Object.keys(hiFlat).sort()).toEqual(Object.keys(enFlat).sort());
  });

  it('has no empty values', () => {
    for (const [key, value] of Object.entries(enFlat)) {
      expect(value.trim(), `en ${key}`).not.toBe('');
    }
    for (const [key, value] of Object.entries(hiFlat)) {
      expect(value.trim(), `hi ${key}`).not.toBe('');
    }
  });

  it('contains zero [hi] placeholders in en.json, hi.json, and non-test app sources (G-08)', () => {
    for (const [key, value] of Object.entries(enFlat)) {
      expect(value.includes('[hi]'), `en ${key} has [hi]`).toBe(false);
    }
    for (const [key, value] of Object.entries(hiFlat)) {
      expect(value.includes('[hi]'), `hi ${key} has [hi]`).toBe(false);
    }

    const appDir = resolve(import.meta.dirname, '../..');
    const sourceFiles = walkAppSourceFiles(appDir);
    expect(sourceFiles.length).toBeGreaterThan(50);
    for (const file of sourceFiles) {
      const content = readFileSync(file, 'utf8');
      expect(content.includes('[hi]'), `${file} still contains [hi]`).toBe(false);
    }
  });

  it('preserves identical interpolation tokens and Latin digits in Hindi translations', () => {
    const allowedPureLatinKeys = new Set(['app.name', 'home.title', 'shell.langEn']);
    for (const key of Object.keys(enFlat)) {
      expect(interpolationTokens(hiFlat[key]!), `tokens mismatch on ${key}`).toEqual(
        interpolationTokens(enFlat[key]!),
      );
      expect(/[\u0966-\u096F]/.test(hiFlat[key]!), `Devanagari numeral in ${key}`).toBe(false);
      if (!allowedPureLatinKeys.has(key)) {
        expect(/[\u0900-\u097F]/.test(hiFlat[key]!), `missing Devanagari text in ${key}`).toBe(
          true,
        );
      }
    }
  });

  it('covers every catalogue error code, department, and category', () => {
    for (const code of CATALOGUE_ERROR_CODES) {
      expect(enFlat[`errors.${code}`], `en errors.${code}`).toBeTruthy();
      expect(hiFlat[`errors.${code}`], `hi errors.${code}`).toBeTruthy();
    }
    for (const code of DEPARTMENT_CODES) {
      expect(enFlat[`catalogue.departments.${code}`]).toBeTruthy();
      expect(hiFlat[`catalogue.departments.${code}`]).toBeTruthy();
    }
    for (const code of CATEGORY_CODES) {
      expect(enFlat[`catalogue.categories.${code}`]).toBeTruthy();
      expect(hiFlat[`catalogue.categories.${code}`]).toBeTruthy();
    }
  });

  it('defines distinct Hindi REPORTED system notes and all fixed system timeline notes (DBO-07)', () => {
    expect(enFlat['timeline.systemNote.REPORTED']).toBe('Report submitted for review.');
    expect(enFlat['timeline.systemNote.REPORTED_ANONYMOUS']).toBe(
      'Anonymous report submitted for review.',
    );
    expect(hiFlat['timeline.systemNote.REPORTED']).toBe('शिकायत समीक्षा के लिए प्रस्तुत की गई।');
    expect(hiFlat['timeline.systemNote.REPORTED_ANONYMOUS']).toBe(
      'गुमनाम शिकायत समीक्षा के लिए प्रस्तुत की गई।',
    );
    expect(hiFlat['timeline.systemNote.REPORTED']).not.toBe(
      hiFlat['timeline.systemNote.REPORTED_ANONYMOUS'],
    );
    for (const code of ['CITIZEN_CONFIRMED', 'DELETED', 'RESTORED'] as const) {
      expect(enFlat[`timeline.systemNote.${code}`]).toBeTruthy();
      expect(hiFlat[`timeline.systemNote.${code}`]).toBeTruthy();
    }
  });

  it('uses the BR-AUTH-04 / BR-AUTH-16 duplicate email wording', () => {
    expect(enFlat['errors.EMAIL_ALREADY_REGISTERED']).toBe('This email is already registered.');
    expect(hiFlat['errors.EMAIL_ALREADY_REGISTERED']).toBe('यह ईमेल पहले से पंजीकृत है।');
  });

  it('explains anonymity per BR-ANO-06 without claiming it hides identity from citizens', () => {
    for (const key of ['report.anonymousHelp', 'detail.identityProtectedBody']) {
      expect(enFlat[key], key).toContain('Anonymous citizen');
      expect(enFlat[key]!.toLowerCase(), key).not.toContain('other citizens cannot');
      expect(enFlat[key]!.toLowerCase(), key).not.toContain('from other citizens');
      expect(hiFlat[key], key).toContain('गुमनाम नागरिक');
      expect(hiFlat[key], key).not.toContain('अन्य नागरिकों से');
      expect(hiFlat[key], key).not.toContain('अन्य नागरिक यह नहीं देख सकते');
    }
  });

  it('defines 3 unique, valid quick titles in English and Hindi for all 16 categories (G-10)', () => {
    const seenEn = new Set<string>();
    const seenHi = new Set<string>();
    for (const code of CATEGORY_CODES) {
      for (const index of ['0', '1', '2']) {
        const key = `report.quickTitles.${code}.${index}`;
        const enText = enFlat[key]!;
        const hiText = hiFlat[key]!;
        expect(enText, `missing en ${key}`).toBeTruthy();
        expect(hiText, `missing hi ${key}`).toBeTruthy();
        expect(enText.length, `en length ${key}`).toBeGreaterThanOrEqual(5);
        expect(enText.length, `en length ${key}`).toBeLessThanOrEqual(120);
        expect(hiText.length, `hi length ${key}`).toBeGreaterThanOrEqual(5);
        expect(hiText.length, `hi length ${key}`).toBeLessThanOrEqual(120);
        expect(seenEn.has(enText.toLowerCase()), `duplicate en quick title: ${enText}`).toBe(false);
        expect(seenHi.has(hiText), `duplicate hi quick title: ${hiText}`).toBe(false);
        seenEn.add(enText.toLowerCase());
        seenHi.add(hiText);
      }
    }
    expect(seenEn.size).toBe(48);
    expect(seenHi.size).toBe(48);
  });

  it('falls back to English when a Hindi translation key is missing at runtime', () => {
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideTransloco({
          config: {
            availableLangs: ['en', 'hi'],
            defaultLang: 'hi',
            fallbackLang: 'en',
            reRenderOnLangChange: true,
            prodMode: true,
            missingHandler: {
              logMissingKey: false,
              useFallbackTranslation: true,
              allowEmpty: false,
            },
          },
        }),
        {
          provide: TRANSLOCO_LOADER,
          useValue: {
            getTranslation: (lang: string) =>
              of(
                lang === 'hi'
                  ? { sample: { present: 'मौजूदा मान' } }
                  : { sample: { present: 'Present value', fallbackOnly: 'English fallback text' } },
              ),
          },
        },
      ],
    });
    const service = TestBed.inject(TranslocoService);
    service.setTranslation(
      { sample: { present: 'Present value', fallbackOnly: 'English fallback text' } },
      'en',
    );
    service.setTranslation({ sample: { present: 'मौजूदा मान' } }, 'hi');
    service.setActiveLang('hi');

    expect(service.translate('sample.present')).toBe('मौजूदा मान');
    const resolved = service.translate('sample.fallbackOnly');
    expect(resolved).toBe('English fallback text');
    expect(resolved.includes('[hi]')).toBe(false);
    expect(resolved).not.toBe('sample.fallbackOnly');
  });
});
