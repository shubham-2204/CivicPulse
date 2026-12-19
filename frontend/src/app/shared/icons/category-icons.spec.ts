import { existsSync, readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import en from '../../../assets/i18n/en.json';
import hi from '../../../assets/i18n/hi.json';
import { CATEGORY_CODES } from '../../core/i18n-catalogue-codes';
import { CategoryTilesComponent } from '../../features/reporting/category-tiles.component';
import { provideTestTransloco } from '../../testing/transloco-testing';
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

  it('renders SVG category icons and supports keyboard roving navigation in CategoryTilesComponent', async () => {
    await TestBed.configureTestingModule({
      imports: [CategoryTilesComponent],
      providers: [provideZonelessChangeDetection(), ...provideTestTransloco({ en, hi })],
    }).compileComponents();

    const fixture = TestBed.createComponent(CategoryTilesComponent);
    const categories = CATEGORY_CODES.map((code, index) => ({
      id: index + 1,
      code,
      name: code,
      departmentId: 1,
      targetHours: 48,
      iconCode: CATEGORY_CODE_TO_ICON_SLUG[code],
    }));
    fixture.componentRef.setInput('categories', categories);
    fixture.componentRef.setInput('departments', [
      { id: 1, code: 'ROADS', name: 'Roads', enabled: true },
    ]);
    fixture.componentRef.setInput('selectedId', 1);
    fixture.detectChanges();

    const root = fixture.nativeElement as HTMLElement;
    const buttons = root.querySelectorAll<HTMLButtonElement>('button.cp-category-tile');
    expect(buttons.length).toBe(16);
    expect(buttons[0]!.getAttribute('tabindex')).toBe('0');
    expect(buttons[1]!.getAttribute('tabindex')).toBe('-1');

    for (const btn of buttons) {
      const iconSvg = btn.querySelector('.cp-category-tile__icon svg');
      expect(iconSvg).toBeTruthy();
      expect(iconSvg?.getAttribute('aria-hidden')).toBe('true');
      expect(btn.getAttribute('data-category-icon')).not.toBe('cat-other');
    }

    let selected: number | null = null;
    fixture.componentInstance.categorySelect.subscribe((id) => {
      selected = id;
    });

    buttons[0]!.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight', bubbles: true }));
    expect(selected).toBe(2);
  });
});
