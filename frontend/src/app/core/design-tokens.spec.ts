import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { CP_COLOR_TOKENS } from './design-tokens.colors';

describe('design tokens (IMP-085)', () => {
  const cssPath = resolve(import.meta.dirname, '../../styles.css');
  const css = readFileSync(cssPath, 'utf8');

  function themeBlock(theme: 'light' | 'dark'): string {
    const double = `[data-theme="${theme}"]`;
    const single = `[data-theme='${theme}']`;
    const startDouble = css.indexOf(double);
    const startSingle = css.indexOf(single);
    const start = startDouble >= 0 ? startDouble : startSingle;
    expect(start, `missing ${double} or ${single}`).toBeGreaterThanOrEqual(0);
    const open = css.indexOf('{', start);
    const close = css.indexOf('\n}', open);
    return css.slice(open, close);
  }

  it('defines every colour token for light theme', () => {
    const block = themeBlock('light');
    for (const token of CP_COLOR_TOKENS) {
      expect(block.includes(`${token}:`), `light missing ${token}`).toBe(true);
    }
  });

  it('defines every colour token for dark theme', () => {
    const block = themeBlock('dark');
    for (const token of CP_COLOR_TOKENS) {
      expect(block.includes(`${token}:`), `dark missing ${token}`).toBe(true);
    }
  });
});
