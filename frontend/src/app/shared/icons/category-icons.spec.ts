import { existsSync, readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { CATEGORY_CODES } from '../../core/i18n/catalogue-codes';
import {
  CATEGORY_CODE_TO_ICON_SLUG,
  CATEGORY_SVG_SHAPES,
  resolveCategoryIconAssetPath,
  resolveCategoryIconName,
  resolveCategoryIconSlug,
  type CategoryIconSlug,
} from './category-icons';
import { CP_ICON_NODES } from './icon-registry';

describe('category SVG artwork and mappings (G-09, C-52)', () => {
  const assetsDir = resolve(import.meta.dirname, '../../../assets/icons/categories');

  it('maps all 16 seeded categories deterministically to 16 distinct non-fallback icons', () => {
    expect(CATEGORY_CODES.length).toBe(16);
    const resolvedSlugs = new Set<string>();

    for (const code of CATEGORY_CODES) {
      const slug = resolveCategoryIconSlug(code);
      const iconName = resolveCategoryIconName(code);
      const assetPath = resolveCategoryIconAssetPath(code);

      expect(slug, `${code} must not use fallback`).not.toBe('other');
      expect(iconName).toBe(`cat-${slug}`);
      expect(assetPath).toBe(`/assets/icons/categories/${slug}.svg`);
      expect(CP_ICON_NODES[iconName].length, `${iconName} nodes`).toBeGreaterThan(0);
      expect(resolveCategoryIconSlug({ code, iconCode: CATEGORY_CODE_TO_ICON_SLUG[code] })).toBe(
        slug,
      );
      expect(
        resolveCategoryIconSlug({ code: null, iconCode: CATEGORY_CODE_TO_ICON_SLUG[code] }),
      ).toBe(slug);
      resolvedSlugs.add(slug);
    }

    expect(resolvedSlugs.size).toBe(16);
  });

  it('uses the safe fallback icon only for unknown or empty category inputs', () => {
    expect(resolveCategoryIconSlug('UNKNOWN_CATEGORY')).toBe('other');
    expect(resolveCategoryIconSlug('')).toBe('other');
    expect(resolveCategoryIconSlug(null)).toBe('other');
    expect(resolveCategoryIconSlug(undefined)).toBe('other');
    expect(resolveCategoryIconName({ code: 'IMAGINARY', iconCode: 'imaginary' })).toBe('cat-other');
    expect(resolveCategoryIconAssetPath('IMAGINARY')).toBe('/assets/icons/categories/other.svg');
  });

  it('ships valid, self-contained 24x24 SVG asset files for all 16 categories and fallback', () => {
    const slugs = Object.keys(CATEGORY_SVG_SHAPES) as CategoryIconSlug[];
    expect(slugs.length).toBe(17);

    for (const slug of slugs) {
      const filePath = resolve(assetsDir, `${slug}.svg`);
      expect(existsSync(filePath), `missing SVG asset ${filePath}`).toBe(true);
      const svg = readFileSync(filePath, 'utf8');

      expect(svg).toContain('viewBox="0 0 24 24"');
      expect(svg).toContain('stroke="currentColor"');
      expect(svg).toContain('stroke-width="2"');
      expect(svg).toContain('xmlns="http://www.w3.org/2000/svg"');
      expect(svg).not.toContain('<filter');
      expect(svg).not.toContain('<script');
      expect(svg).not.toContain('<image');
      expect(svg.replace('xmlns="http://www.w3.org/2000/svg"', '')).not.toMatch(/https?:\/\//i);

      const shape = CATEGORY_SVG_SHAPES[slug];
      for (const d of shape.paths) {
        expect(svg, `${slug}.svg missing path ${d}`).toContain(`d="${d}"`);
      }
      for (const c of shape.circles ?? []) {
        expect(svg, `${slug}.svg missing circle`).toContain(`cx="${c.cx}" cy="${c.cy}" r="${c.r}"`);
      }
    }
  });
});
