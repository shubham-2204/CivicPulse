import { CATEGORY_CODES, type CatalogueCategoryCode } from '../../core/i18n-catalogue-codes';

export const QUICK_TITLE_INDICES = ['0', '1', '2'] as const;
export type QuickTitleIndex = (typeof QUICK_TITLE_INDICES)[number];

const KNOWN_CATEGORY_CODES = new Set<string>(CATEGORY_CODES);

/**
 * Returns deterministic translation keys `report.quickTitles.<CATEGORY_CODE>.0..2`
 * for any seeded complaint category (F-RPT-06 / BR-RPT-13 / G-10), or an empty list
 * for unknown/unselected categories.
 */
export function quickTitleKeysForCategory(categoryCode: string | null | undefined): string[] {
  if (!categoryCode) {
    return [];
  }
  const normalized = categoryCode.trim().toUpperCase();
  if (!KNOWN_CATEGORY_CODES.has(normalized)) {
    return [];
  }
  const code = normalized as CatalogueCategoryCode;
  return QUICK_TITLE_INDICES.map((index) => `report.quickTitles.${code}.${index}`);
}
