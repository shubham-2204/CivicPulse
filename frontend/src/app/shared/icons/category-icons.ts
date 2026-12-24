import type { CatalogueCategoryCode } from '../../core/i18n/catalogue-codes';

export type CategoryIconSlug =
  | 'road'
  | 'streetlight'
  | 'garbage'
  | 'water'
  | 'drain'
  | 'sewer'
  | 'waterlogging'
  | 'animal'
  | 'carcass'
  | 'encroachment'
  | 'hoarding'
  | 'park'
  | 'tree'
  | 'toilet'
  | 'mosquito'
  | 'footpath'
  | 'other';

export type CpCategoryIconName = `cat-${CategoryIconSlug}`;

export interface CategorySvgShape {
  paths: readonly string[];
  circles?: readonly { cx: number; cy: number; r: number }[];
}

/**
 * Original 24x24 single-colour outline pictograms (2px stroke, round caps/joins, currentColor)
 * implementing DESIGN.md section 13.10 (C-52) for all 16 seeded categories + unknown fallback.
 */
export const CATEGORY_SVG_SHAPES: Record<CategoryIconSlug, CategorySvgShape> = {
  road: {
    paths: ['M4 20 L8.5 4', 'M20 20 L15.5 4', 'M12 5 V7.5', 'M12 10.75 V13.25', 'M12 16.5 V19.5'],
  },
  streetlight: {
    paths: [
      'M4 21 H10',
      'M7 21 V7 A3 3 0 0 1 10 4 H15 A3 3 0 0 1 18 7',
      'M14.5 7 H20.5 L19.5 10 H15.5 Z',
      'M15 13 L14 15.5',
      'M17.5 13.5 V16.5',
      'M20 13 L21 15.5',
    ],
  },
  garbage: {
    paths: [
      'M4 7 H20',
      'M9 7 V5 A1 1 0 0 1 10 4 H14 A1 1 0 0 1 15 5 V7',
      'M6 7 L7 19 A2 2 0 0 0 9 21 H15 A2 2 0 0 0 17 19 L18 7',
      'M10 11 V17',
      'M14 11 V17',
    ],
  },
  water: {
    paths: [
      'M12 2.5 C12 2.5 9 6 9 8 A3 3 0 0 0 15 8 C15 6 12 2.5 12 2.5 Z',
      'M9 13 H15',
      'M12 13 V16.5',
      'M4 15 V19',
      'M4 17 H16 A2.5 2.5 0 0 1 18.5 19.5 V21',
    ],
  },
  drain: {
    paths: [
      'M6 5 H18 A3 3 0 0 1 21 8 V16 A3 3 0 0 1 18 19 H6 A3 3 0 0 1 3 16 V8 A3 3 0 0 1 6 5 Z',
      'M7.5 8.5 V15.5',
      'M10.5 8.5 V15.5',
      'M13.5 8.5 V15.5',
      'M16.5 8.5 V15.5',
    ],
  },
  sewer: {
    paths: [
      'M4 17.5 A8 3 0 1 0 20 17.5 A8 3 0 1 0 4 17.5 Z',
      'M8.5 17.5 H15.5',
      'M8 12.5 C7 11 9 9.5 8 8 C7.5 7 8 6 8.5 5',
      'M12 12 C11 10.5 13 9 12 7.5 C11.5 6.5 12 5 12.5 4',
      'M16 12.5 C15 11 17 9.5 16 8 C15.5 7 16 6 16.5 5',
    ],
  },
  waterlogging: {
    paths: [
      'M3 15.5 C5 14 7 17 9 15.5 C11 14 13 17 15 15.5 C17 14 19 17 21 15.5',
      'M3 19.5 C5 18 7 21 9 19.5 C11 18 13 21 15 19.5 C17 18 19 21 21 19.5',
    ],
    circles: [
      { cx: 12, cy: 9.5, r: 5 },
      { cx: 12, cy: 9.5, r: 1.5 },
    ],
  },
  animal: {
    paths: [
      'M4 9 C4 7.5 5.5 7 6.5 8.5 L7.5 11 H14.5 L16.5 7 L18 9 H20.5 A1 1 0 0 1 21.5 10 V11.5 L19 13 L18 15.5 H8 L6.5 11',
      'M8.5 15.5 V20',
      'M11 15.5 V20',
      'M15.5 15.5 V20',
      'M18 15.5 V20',
    ],
  },
  carcass: {
    paths: [
      'M7.5 17 C7.5 14.5 9.3 13 11 13 C12.7 13 14.5 14.5 14.5 17 C14.5 18.5 13.3 19.5 12 19 L11 18.7 L10 19 C8.7 19.5 7.5 18.5 7.5 17 Z',
      'M16 5.5 H21',
    ],
    circles: [
      { cx: 6, cy: 12, r: 1.25 },
      { cx: 9, cy: 9, r: 1.25 },
      { cx: 13, cy: 9, r: 1.25 },
      { cx: 16, cy: 12, r: 1.25 },
    ],
  },
  encroachment: {
    paths: [
      'M11 3 H15',
      'M13 3 V7.5',
      'M13 10.5 V13.5',
      'M13 16.5 V21',
      'M11 21 H15',
      'M5 7.5 H19 A1 1 0 0 1 20 8.5 V15.5 A1 1 0 0 1 19 16.5 H5 A1 1 0 0 1 4 15.5 V8.5 A1 1 0 0 1 5 7.5 Z',
    ],
  },
  hoarding: {
    paths: [
      'M4.5 5 H19.5 A1.5 1.5 0 0 1 21 6.5 V12.5 A1.5 1.5 0 0 1 19.5 14 H4.5 A1.5 1.5 0 0 1 3 12.5 V6.5 A1.5 1.5 0 0 1 4.5 5 Z',
      'M7 8.5 H17',
      'M7 11 H13',
      'M7.5 14 V20',
      'M16.5 14 V20',
      'M4 20 H20',
    ],
  },
  park: {
    paths: [
      'M8 13.5 V20',
      'M13.5 13 H20.5',
      'M13 16.5 H21',
      'M15 13 V16.5',
      'M19 13 V16.5',
      'M14.5 16.5 V20',
      'M19.5 16.5 V20',
    ],
    circles: [{ cx: 8, cy: 9, r: 4.5 }],
  },
  tree: {
    paths: ['M3 20 H11', 'M6 20 V15 L7.5 16 L9 14.5 V20', 'M9.5 15 L15 11.5'],
    circles: [{ cx: 17.5, cy: 9.5, r: 4 }],
  },
  toilet: {
    paths: [
      'M4 3 H12.5 V21 H4 Z',
      'M10 12 H10.5',
      'M15.5 14.5 V11.5 A2.5 2.5 0 0 1 20.5 11.5 V14.5',
      'M16.8 14.5 V21',
      'M19.2 14.5 V21',
    ],
    circles: [{ cx: 18, cy: 6.5, r: 2 }],
  },
  mosquito: {
    paths: [
      'M12 2.5 V5',
      'M10.5 10.5 C10.5 8.8 13.5 8.8 13.5 10.5 C13.5 14 12.8 18.5 12 19.5 C11.2 18.5 10.5 14 10.5 10.5 Z',
      'M10.5 10 C6.5 7.5 3.5 8.5 4 11 C4.5 13 8 12.5 10.5 11.5',
      'M13.5 10 C17.5 7.5 20.5 8.5 20 11 C19.5 13 16 12.5 13.5 11.5',
      'M10.5 13 L6.5 16.5',
      'M13.5 13 L17.5 16.5',
      'M11 15.5 L7.5 20.5',
      'M13 15.5 L16.5 20.5',
    ],
    circles: [{ cx: 12, cy: 6.5, r: 1.5 }],
  },
  footpath: {
    paths: [
      'M4 4 H20 A1 1 0 0 1 21 5 V19 A1 1 0 0 1 20 20 H4 A1 1 0 0 1 3 19 V5 A1 1 0 0 1 4 4 Z',
      'M3 12 H21',
      'M12 4 V12',
      'M10 12 V20',
      'M15 4 L16.5 7.5 L14.5 9 L17.5 12',
    ],
  },
  other: {
    paths: [],
    circles: [
      { cx: 12, cy: 12, r: 9 },
      { cx: 8.5, cy: 12, r: 1 },
      { cx: 12, cy: 12, r: 1 },
      { cx: 15.5, cy: 12, r: 1 },
    ],
  },
};

/** Deterministic mapping from all 16 seeded category codes to their artwork slug. */
export const CATEGORY_CODE_TO_ICON_SLUG: Readonly<
  Record<CatalogueCategoryCode, Exclude<CategoryIconSlug, 'other'>>
> = {
  ROADS: 'road',
  STREETLIGHTS: 'streetlight',
  GARBAGE: 'garbage',
  WATER_SUPPLY: 'water',
  DRAINAGE: 'drain',
  SEWER_OVERFLOW: 'sewer',
  WATERLOGGING: 'waterlogging',
  STRAY_ANIMALS: 'animal',
  DEAD_ANIMAL_REMOVAL: 'carcass',
  ENCROACHMENT: 'encroachment',
  ILLEGAL_HOARDINGS: 'hoarding',
  PARKS_AND_GARDENS: 'park',
  FALLEN_TREES: 'tree',
  PUBLIC_TOILETS: 'toilet',
  MOSQUITO_CONTROL: 'mosquito',
  DAMAGED_FOOTPATHS: 'footpath',
};

const KNOWN_ICON_SLUGS = new Set<string>(Object.keys(CATEGORY_SVG_SHAPES));

export interface CategoryIconInput {
  code?: string | null;
  iconCode?: string | null;
}

/**
 * Resolves a complaint category (by stable category code or iconCode) to its deterministic
 * artwork slug, using 'other' only for genuinely unknown categories.
 */
export function resolveCategoryIconSlug(
  input: CategoryIconInput | string | null | undefined,
): CategoryIconSlug {
  if (!input) {
    return 'other';
  }
  if (typeof input === 'string') {
    const trimmed = input.trim();
    if (!trimmed) {
      return 'other';
    }
    const upper = trimmed.toUpperCase() as CatalogueCategoryCode;
    if (upper in CATEGORY_CODE_TO_ICON_SLUG) {
      return CATEGORY_CODE_TO_ICON_SLUG[upper];
    }
    const lower = trimmed.toLowerCase();
    if (KNOWN_ICON_SLUGS.has(lower)) {
      return lower as CategoryIconSlug;
    }
    return 'other';
  }

  const code = input.code?.trim().toUpperCase() as CatalogueCategoryCode | undefined;
  if (code && code in CATEGORY_CODE_TO_ICON_SLUG) {
    return CATEGORY_CODE_TO_ICON_SLUG[code];
  }

  const iconCode = input.iconCode?.trim().toLowerCase();
  if (iconCode && KNOWN_ICON_SLUGS.has(iconCode)) {
    return iconCode as CategoryIconSlug;
  }

  return 'other';
}

/** Resolves a complaint category to its registered CpIconComponent icon name (`cat-<slug>`). */
export function resolveCategoryIconName(
  input: CategoryIconInput | string | null | undefined,
): CpCategoryIconName {
  return `cat-${resolveCategoryIconSlug(input)}`;
}

/** Resolves a complaint category to its static SVG asset path under `/assets/icons/categories/`. */
export function resolveCategoryIconAssetPath(
  input: CategoryIconInput | string | null | undefined,
): string {
  return `/assets/icons/categories/${resolveCategoryIconSlug(input)}.svg`;
}
