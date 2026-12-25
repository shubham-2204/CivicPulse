import { Provider } from '@angular/core';
import { provideTransloco, TRANSLOCO_LOADER, TranslocoService } from '@jsverse/transloco';
import { of } from 'rxjs';

type TranslationTree = Record<string, unknown>;

/** Inline Transloco for component tests (no HTTP asset fetch). */
export function provideTestTransloco(
  translations: TranslationTree | Record<string, TranslationTree>,
): Provider[] {
  const byLang = normalizeLangMap(translations);
  const available = Object.keys(byLang);
  return [
    provideTransloco({
      config: {
        availableLangs: available,
        defaultLang: available[0]!,
        reRenderOnLangChange: true,
        prodMode: true,
      },
    }),
    {
      provide: TRANSLOCO_LOADER,
      useValue: {
        getTranslation: (lang: string) => of(byLang[lang] ?? byLang[available[0]!]!),
      },
    },
  ];
}

export function seedTranslations(
  service: TranslocoService,
  translations: TranslationTree,
  lang = 'en',
): void {
  service.setTranslation(translations, lang);
  service.setActiveLang(lang);
}

function normalizeLangMap(
  translations: TranslationTree | Record<string, TranslationTree>,
): Record<string, TranslationTree> {
  if (looksLikeLangMap(translations)) {
    return translations as Record<string, TranslationTree>;
  }
  return { en: translations as TranslationTree };
}

function looksLikeLangMap(value: TranslationTree | Record<string, TranslationTree>): boolean {
  const keys = Object.keys(value);
  return keys.length > 0 && keys.every((key) => key === 'en' || key === 'hi');
}
