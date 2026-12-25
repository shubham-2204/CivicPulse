import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';

/** Colour token names from DESIGN §10.1 — both themes must define each. */
const CP_COLOR_TOKENS = [
  '--cp-color-primary',
  '--cp-color-primary-hover',
  '--cp-color-primary-active',
  '--cp-color-primary-subtle',
  '--cp-color-text-on-primary',
  '--cp-color-secondary',
  '--cp-color-secondary-hover',
  '--cp-color-secondary-subtle',
  '--cp-color-accent',
  '--cp-color-text-link',
  '--cp-color-bg-page',
  '--cp-color-bg-surface',
  '--cp-color-bg-raised',
  '--cp-color-bg-sunken',
  '--cp-color-bg-row-hover',
  '--cp-color-bg-overlay',
  '--cp-color-bg-utility',
  '--cp-color-text-primary',
  '--cp-color-text-secondary',
  '--cp-color-text-muted',
  '--cp-color-bg-inverse',
  '--cp-color-text-inverse',
  '--cp-color-text-utility',
  '--cp-color-text-utility-muted',
  '--cp-color-border-subtle',
  '--cp-color-border-control',
  '--cp-color-focus-ring',
  '--cp-color-focus-ring-on-dark',
  '--cp-color-bg-disabled',
  '--cp-color-text-disabled',
  '--cp-color-border-disabled',
  '--cp-color-bar-track',
  '--cp-color-success-fg',
  '--cp-color-success-bg',
  '--cp-color-success-border',
  '--cp-color-success-text',
  '--cp-color-warning-fg',
  '--cp-color-warning-bg',
  '--cp-color-warning-border',
  '--cp-color-warning-text',
  '--cp-color-error-fg',
  '--cp-color-error-bg',
  '--cp-color-error-border',
  '--cp-color-error-text',
  '--cp-color-info-fg',
  '--cp-color-info-bg',
  '--cp-color-info-border',
  '--cp-color-info-text',
  '--cp-color-text-on-danger',
  '--cp-color-status-reported-text',
  '--cp-color-status-reported-bg',
  '--cp-color-status-reported-border',
  '--cp-color-status-assigned-text',
  '--cp-color-status-assigned-bg',
  '--cp-color-status-assigned-border',
  '--cp-color-status-in-progress-text',
  '--cp-color-status-in-progress-bg',
  '--cp-color-status-in-progress-border',
  '--cp-color-status-resolved-text',
  '--cp-color-status-resolved-bg',
  '--cp-color-status-resolved-border',
  '--cp-color-status-closed-text',
  '--cp-color-status-closed-bg',
  '--cp-color-status-closed-border',
  '--cp-color-status-rejected-text',
  '--cp-color-status-rejected-bg',
  '--cp-color-status-rejected-border',
  '--cp-color-status-overdue-text',
  '--cp-color-status-overdue-bg',
  '--cp-color-status-overdue-border',
  '--cp-color-priority-high',
  '--cp-color-priority-medium',
  '--cp-color-priority-low',
  '--cp-color-priority-closed',
  '--cp-color-priority-high-text',
  '--cp-color-priority-medium-text',
  '--cp-color-priority-low-text',
  '--cp-color-priority-closed-text',
] as const;

describe('design tokens (IMP-085)', () => {
  const stylesDir = import.meta.dirname;
  const css = readFileSync(resolve(stylesDir, 'tokens.css'), 'utf8');
  const baseCss = readFileSync(resolve(stylesDir, 'base.css'), 'utf8');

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

  it('imports the style partials with the tokens first', () => {
    const entry = readFileSync(resolve(import.meta.dirname, '../styles.css'), 'utf8');
    const imports = [...entry.matchAll(/@import '\.\/styles\/([a-z-]+\.css)';/g)].map(
      (match) => match[1],
    );
    expect(imports).toEqual([
      'tokens.css',
      'base.css',
      'layout.css',
      'map-markers.css',
      'print.css',
    ]);
  });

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

  it('activates Hindi line-height tokens under :root:lang(hi)', () => {
    const start = baseCss.indexOf(':root:lang(hi)');
    expect(start).toBeGreaterThanOrEqual(0);
    const open = baseCss.indexOf('{', start);
    const close = baseCss.indexOf('\n}', open);
    const block = baseCss.slice(open, close);
    for (const role of [
      'kpi',
      'h1',
      'h2',
      'h3',
      'h4',
      'body',
      'body-sm',
      'label',
      'caption',
      'button',
      'table-head',
      'table-cell',
      'mono',
    ]) {
      expect(
        block.includes(`--cp-line-height-${role}: var(--cp-line-height-${role}-hi)`),
        `missing Hindi line-height mapping for ${role}`,
      ).toBe(true);
    }
  });

  it('meets WCAG 2.1 AA contrast ratios across light and dark semantic token pairs', () => {
    function parseVariables(block: string): Record<string, string> {
      const vars: Record<string, string> = {};
      for (const match of block.matchAll(/(--cp-color-[a-z0-9-]+)\s*:\s*([^;]+);/g)) {
        vars[match[1]!] = match[2]!.trim();
      }
      return vars;
    }

    function luminance(hex: string): number {
      const normalized = hex.replace('#', '');
      const r = parseInt(normalized.slice(0, 2), 16) / 255;
      const g = parseInt(normalized.slice(2, 4), 16) / 255;
      const b = parseInt(normalized.slice(4, 6), 16) / 255;
      const toLinear = (c: number) =>
        c <= 0.03928 ? c / 12.92 : Math.pow((c + 0.055) / 1.055, 2.4);
      return 0.2126 * toLinear(r) + 0.7152 * toLinear(g) + 0.0722 * toLinear(b);
    }

    function contrast(fg: string, bg: string): number {
      const l1 = luminance(fg);
      const l2 = luminance(bg);
      const lighter = Math.max(l1, l2);
      const darker = Math.min(l1, l2);
      return (lighter + 0.05) / (darker + 0.05);
    }

    const textPairs: [string, string][] = [
      ['--cp-color-text-primary', '--cp-color-bg-page'],
      ['--cp-color-text-primary', '--cp-color-bg-surface'],
      ['--cp-color-text-secondary', '--cp-color-bg-surface'],
      ['--cp-color-text-muted', '--cp-color-bg-surface'],
      ['--cp-color-text-link', '--cp-color-bg-surface'],
      ['--cp-color-text-on-primary', '--cp-color-primary'],
      ['--cp-color-text-on-danger', '--cp-color-error-fg'],
      ['--cp-color-text-utility', '--cp-color-bg-utility'],
      ['--cp-color-text-utility-muted', '--cp-color-bg-utility'],
      ['--cp-color-error-text', '--cp-color-bg-surface'],
      ['--cp-color-status-reported-text', '--cp-color-status-reported-bg'],
      ['--cp-color-status-assigned-text', '--cp-color-status-assigned-bg'],
      ['--cp-color-status-in-progress-text', '--cp-color-status-in-progress-bg'],
      ['--cp-color-status-resolved-text', '--cp-color-status-resolved-bg'],
      ['--cp-color-status-closed-text', '--cp-color-status-closed-bg'],
      ['--cp-color-status-rejected-text', '--cp-color-status-rejected-bg'],
      ['--cp-color-status-overdue-text', '--cp-color-status-overdue-bg'],
    ];

    const controlPairs: [string, string][] = [
      ['--cp-color-border-control', '--cp-color-bg-surface'],
      ['--cp-color-focus-ring', '--cp-color-bg-surface'],
      ['--cp-color-focus-ring-on-dark', '--cp-color-bg-utility'],
    ];

    for (const theme of ['light', 'dark'] as const) {
      const vars = parseVariables(themeBlock(theme));
      for (const [fgKey, bgKey] of textPairs) {
        const ratio = contrast(vars[fgKey]!, vars[bgKey]!);
        expect(ratio, `${theme} ${fgKey} on ${bgKey} = ${ratio.toFixed(2)}`).toBeGreaterThanOrEqual(
          4.5,
        );
      }
      for (const [fgKey, bgKey] of controlPairs) {
        const ratio = contrast(vars[fgKey]!, vars[bgKey]!);
        expect(ratio, `${theme} ${fgKey} on ${bgKey} = ${ratio.toFixed(2)}`).toBeGreaterThanOrEqual(
          3.0,
        );
      }
    }
  });
});
