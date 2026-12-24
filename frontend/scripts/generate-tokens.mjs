import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import * as prettier from 'prettier';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const root = path.join(__dirname, '..');

const light = {
  '--cp-color-primary': '#1B4F8F',
  '--cp-color-primary-hover': '#163F73',
  '--cp-color-primary-active': '#11335D',
  '--cp-color-primary-subtle': '#E6EEF8',
  '--cp-color-text-on-primary': '#FFFFFF',
  '--cp-color-secondary': '#394B5E',
  '--cp-color-secondary-hover': '#2B3A4A',
  '--cp-color-secondary-subtle': '#E8EDF2',
  '--cp-color-accent': '#A3365C',
  '--cp-color-text-link': '#1B4F8F',
  '--cp-color-bg-page': '#F5F7FA',
  '--cp-color-bg-surface': '#FFFFFF',
  '--cp-color-bg-raised': '#FFFFFF',
  '--cp-color-bg-sunken': '#EDF1F6',
  '--cp-color-bg-row-hover': '#EEF3F9',
  '--cp-color-bg-overlay': 'rgba(10, 16, 23, 0.60)',
  '--cp-color-bg-utility': '#14324F',
  '--cp-color-text-primary': '#1A2330',
  '--cp-color-text-secondary': '#46515F',
  '--cp-color-text-muted': '#5B6675',
  '--cp-color-bg-inverse': '#1A2330',
  '--cp-color-text-inverse': '#FFFFFF',
  '--cp-color-text-utility': '#FFFFFF',
  '--cp-color-text-utility-muted': '#C9D6E6',
  '--cp-color-border-subtle': '#DCE2EA',
  '--cp-color-border-control': '#6B7686',
  '--cp-color-focus-ring': '#0B3D91',
  '--cp-color-focus-ring-on-dark': '#FFFFFF',
  '--cp-color-bg-disabled': '#E6EAF0',
  '--cp-color-text-disabled': '#7B8593',
  '--cp-color-border-disabled': '#C5CDD8',
  '--cp-color-bar-track': '#DCE2EA',
  '--cp-color-success-fg': '#1B6E2F',
  '--cp-color-success-bg': '#E4F4E7',
  '--cp-color-success-border': '#2E7D32',
  '--cp-color-success-text': '#14501F',
  '--cp-color-warning-fg': '#8A5A00',
  '--cp-color-warning-bg': '#FFF4D6',
  '--cp-color-warning-border': '#B7791F',
  '--cp-color-warning-text': '#5E3D00',
  '--cp-color-error-fg': '#B3261E',
  '--cp-color-error-bg': '#FDECEA',
  '--cp-color-error-border': '#B3261E',
  '--cp-color-error-text': '#8F1D14',
  '--cp-color-info-fg': '#14467F',
  '--cp-color-info-bg': '#E6F0FB',
  '--cp-color-info-border': '#1F6FB5',
  '--cp-color-info-text': '#103C6D',
  '--cp-color-text-on-danger': '#FFFFFF',
  '--cp-color-status-reported-text': '#6B4700',
  '--cp-color-status-reported-bg': '#FFF4D6',
  '--cp-color-status-reported-border': '#B7791F',
  '--cp-color-status-assigned-text': '#14467F',
  '--cp-color-status-assigned-bg': '#E3EEFB',
  '--cp-color-status-assigned-border': '#1F6FB5',
  '--cp-color-status-in-progress-text': '#4A2A8C',
  '--cp-color-status-in-progress-bg': '#EEE8FA',
  '--cp-color-status-in-progress-border': '#6B46C1',
  '--cp-color-status-resolved-text': '#0B5A55',
  '--cp-color-status-resolved-bg': '#DDF3F1',
  '--cp-color-status-resolved-border': '#0F8A82',
  '--cp-color-status-closed-text': '#1B5E2B',
  '--cp-color-status-closed-bg': '#E1F3E4',
  '--cp-color-status-closed-border': '#2E7D32',
  '--cp-color-status-rejected-text': '#3F4650',
  '--cp-color-status-rejected-bg': '#ECEEF1',
  '--cp-color-status-rejected-border': '#5F6B7A',
  '--cp-color-status-overdue-text': '#8F1D14',
  '--cp-color-status-overdue-bg': '#FDE8E6',
  '--cp-color-status-overdue-border': '#B3261E',
  '--cp-color-priority-high': '#B3261E',
  '--cp-color-priority-medium': '#B45309',
  '--cp-color-priority-low': '#4A6B8F',
  '--cp-color-priority-closed': '#2E7D32',
  '--cp-color-priority-high-text': '#B3261E',
  '--cp-color-priority-medium-text': '#8F4300',
  '--cp-color-priority-low-text': '#46515F',
  '--cp-color-priority-closed-text': '#1B5E2B',
  '--cp-shadow-1': '0 1px 2px rgba(16, 24, 40, 0.08)',
  '--cp-shadow-2': '0 4px 12px rgba(16, 24, 40, 0.12)',
  '--cp-shadow-3': '0 12px 32px rgba(16, 24, 40, 0.20)',
};

const dark = {
  '--cp-color-primary': '#6AA6EA',
  '--cp-color-primary-hover': '#8BBCF2',
  '--cp-color-primary-active': '#A9CEF6',
  '--cp-color-primary-subtle': '#14304F',
  '--cp-color-text-on-primary': '#0A1A2E',
  '--cp-color-secondary': '#B8C7D8',
  '--cp-color-secondary-hover': '#D3DEEA',
  '--cp-color-secondary-subtle': '#1F2A38',
  '--cp-color-accent': '#E58BAA',
  '--cp-color-text-link': '#6AA6EA',
  '--cp-color-bg-page': '#0E141C',
  '--cp-color-bg-surface': '#161F2B',
  '--cp-color-bg-raised': '#1D2837',
  '--cp-color-bg-sunken': '#0A1017',
  '--cp-color-bg-row-hover': '#1F2B3B',
  '--cp-color-bg-overlay': 'rgba(0, 0, 0, 0.65)',
  '--cp-color-bg-utility': '#0A1017',
  '--cp-color-text-primary': '#E8EDF3',
  '--cp-color-text-secondary': '#B8C2CF',
  '--cp-color-text-muted': '#94A0AF',
  '--cp-color-bg-inverse': '#E8EDF3',
  '--cp-color-text-inverse': '#0E141C',
  '--cp-color-text-utility': '#E8EDF3',
  '--cp-color-text-utility-muted': '#B8C2CF',
  '--cp-color-border-subtle': '#2A3748',
  '--cp-color-border-control': '#7F8EA3',
  '--cp-color-focus-ring': '#9CC3FF',
  '--cp-color-focus-ring-on-dark': '#9CC3FF',
  '--cp-color-bg-disabled': '#232D3B',
  '--cp-color-text-disabled': '#7C8896',
  '--cp-color-border-disabled': '#37445A',
  '--cp-color-bar-track': '#2A3748',
  '--cp-color-success-fg': '#7FD18B',
  '--cp-color-success-bg': '#14361B',
  '--cp-color-success-border': '#4CAF50',
  '--cp-color-success-text': '#A5E3AD',
  '--cp-color-warning-fg': '#F2C14E',
  '--cp-color-warning-bg': '#3A2E0B',
  '--cp-color-warning-border': '#B7791F',
  '--cp-color-warning-text': '#F7D77F',
  '--cp-color-error-fg': '#FF8A80',
  '--cp-color-error-bg': '#4A1713',
  '--cp-color-error-border': '#E5645A',
  '--cp-color-error-text': '#FFB4AD',
  '--cp-color-info-fg': '#8EC0F5',
  '--cp-color-info-bg': '#12304F',
  '--cp-color-info-border': '#4F8FD0',
  '--cp-color-info-text': '#B3D4F8',
  '--cp-color-text-on-danger': '#2B0A07',
  '--cp-color-status-reported-text': '#F2C14E',
  '--cp-color-status-reported-bg': '#3A2E0B',
  '--cp-color-status-reported-border': '#B7791F',
  '--cp-color-status-assigned-text': '#8EC0F5',
  '--cp-color-status-assigned-bg': '#12304F',
  '--cp-color-status-assigned-border': '#4F8FD0',
  '--cp-color-status-in-progress-text': '#C4B0F5',
  '--cp-color-status-in-progress-bg': '#2A1F4D',
  '--cp-color-status-in-progress-border': '#8E73D9',
  '--cp-color-status-resolved-text': '#6FD6CC',
  '--cp-color-status-resolved-bg': '#0E3B38',
  '--cp-color-status-resolved-border': '#2BA89E',
  '--cp-color-status-closed-text': '#8EDB98',
  '--cp-color-status-closed-bg': '#14361B',
  '--cp-color-status-closed-border': '#4CAF50',
  '--cp-color-status-rejected-text': '#C3CBD6',
  '--cp-color-status-rejected-bg': '#2A313B',
  '--cp-color-status-rejected-border': '#8793A3',
  '--cp-color-status-overdue-text': '#FF9C93',
  '--cp-color-status-overdue-bg': '#4A1713',
  '--cp-color-status-overdue-border': '#E5645A',
  '--cp-color-priority-high': '#B3261E',
  '--cp-color-priority-medium': '#B45309',
  '--cp-color-priority-low': '#4A6B8F',
  '--cp-color-priority-closed': '#2E7D32',
  '--cp-color-priority-high-text': '#FF8A80',
  '--cp-color-priority-medium-text': '#FFB066',
  '--cp-color-priority-low-text': '#B8C2CF',
  '--cp-color-priority-closed-text': '#8EDB98',
  '--cp-shadow-1': '0 1px 2px rgba(0, 0, 0, 0.40)',
  '--cp-shadow-2': '0 4px 12px rgba(0, 0, 0, 0.45)',
  '--cp-shadow-3': '0 12px 32px rgba(0, 0, 0, 0.55)',
};

function block(selector, map) {
  const body = Object.entries(map)
    .map(([k, v]) => `  ${k}: ${v};`)
    .join('\n');
  return `${selector} {\n${body}\n}\n`;
}

const shared = `:root {
  --cp-font-family-ui: system-ui, "Segoe UI", Roboto, "Helvetica Neue", Arial, "Nirmala UI", "Noto Sans Devanagari", "Mangal", sans-serif;
  --cp-font-family-mono: ui-monospace, "Cascadia Mono", Consolas, "Liberation Mono", monospace;
  --cp-font-weight-regular: 400;
  --cp-font-weight-semibold: 600;
  --cp-font-weight-bold: 700;
  --cp-font-size-kpi: 2rem;
  --cp-font-size-h1: 1.75rem;
  --cp-font-size-h2: 1.375rem;
  --cp-font-size-h3: 1.125rem;
  --cp-font-size-h4: 1rem;
  --cp-font-size-body: 1rem;
  --cp-font-size-body-sm: 0.875rem;
  --cp-font-size-label: 0.875rem;
  --cp-font-size-caption: 0.8125rem;
  --cp-font-size-button: 1rem;
  --cp-font-size-table-head: 0.8125rem;
  --cp-font-size-table-cell: 0.875rem;
  --cp-font-size-mono: 0.9375rem;
  --cp-line-height-kpi: 1.2;
  --cp-line-height-kpi-hi: 1.35;
  --cp-line-height-h1: 1.25;
  --cp-line-height-h1-hi: 1.4;
  --cp-line-height-h2: 1.3;
  --cp-line-height-h2-hi: 1.45;
  --cp-line-height-h3: 1.35;
  --cp-line-height-h3-hi: 1.5;
  --cp-line-height-h4: 1.4;
  --cp-line-height-h4-hi: 1.55;
  --cp-line-height-body: 1.5;
  --cp-line-height-body-hi: 1.65;
  --cp-line-height-body-sm: 1.45;
  --cp-line-height-body-sm-hi: 1.6;
  --cp-line-height-label: 1.35;
  --cp-line-height-label-hi: 1.5;
  --cp-line-height-caption: 1.35;
  --cp-line-height-caption-hi: 1.5;
  --cp-line-height-button: 1.25;
  --cp-line-height-button-hi: 1.4;
  --cp-line-height-table-head: 1.3;
  --cp-line-height-table-head-hi: 1.45;
  --cp-line-height-table-cell: 1.4;
  --cp-line-height-table-cell-hi: 1.55;
  --cp-line-height-mono: 1.4;
  --cp-line-height-mono-hi: 1.55;
  --cp-measure-reading: 45rem;
  --cp-space-0: 0;
  --cp-space-1: 0.25rem;
  --cp-space-1h: 0.375rem;
  --cp-space-2: 0.5rem;
  --cp-space-3: 0.75rem;
  --cp-space-4: 1rem;
  --cp-space-5: 1.25rem;
  --cp-space-6: 1.5rem;
  --cp-space-8: 2rem;
  --cp-space-10: 2.5rem;
  --cp-space-12: 3rem;
  --cp-space-16: 4rem;
  --cp-radius-sm: 0.25rem;
  --cp-radius-md: 0.5rem;
  --cp-radius-lg: 0.75rem;
  --cp-radius-pill: 62.5rem;
  --cp-border-width-1: 1px;
  --cp-border-width-2: 2px;
  --cp-border-width-focus: 3px;
  --cp-focus-offset: 2px;
  --cp-container-standard: 75rem;
  --cp-container-wide: 80rem;
  --cp-container-form: 40rem;
  --cp-container-auth-card: 28rem;
  --cp-gutter: 1rem;
  --cp-utility-bar-height: 2.5rem;
  --cp-header-height: 4rem;
  --cp-sidebar-width: 16rem;
  --cp-drawer-width: min(20rem, 85vw);
  --cp-touch-target: 2.75rem;
  --cp-target-gap: 0.5rem;
  --cp-control-height-md: var(--cp-touch-target);
  --cp-control-height-sm: 2.25rem;
  --cp-table-row-comfortable: max(3rem, var(--cp-touch-target));
  --cp-table-row-compact: 2.5rem;
  --cp-tile-min-width-phone: 9.5rem;
  --cp-tile-min-width-default: 13rem;
  --cp-dialog-max-width: 32rem;
  --cp-map-height-phone: 18rem;
  --cp-map-height-tablet: 24rem;
  --cp-map-height-desktop: 32rem;
  --cp-picker-map-height-phone: 18rem;
  --cp-picker-map-height-desktop: 22rem;
  --cp-marker-size: 2rem;
  --cp-marker-hit-size: 2.75rem;
  --cp-photo-thumb-size: 4.5rem;
  --cp-chip-height: 1.75rem;
  --cp-icon-sm: 1rem;
  --cp-icon-md: 1.25rem;
  --cp-icon-lg: 1.5rem;
  --cp-icon-xl: 2rem;
  --cp-icon-tile: 2.5rem;
  --cp-bp-phone-min: 360px;
  --cp-bp-tablet: 768px;
  --cp-bp-desktop: 1024px;
  --cp-container-compact-min: 40rem;
  --cp-container-full-min: 56rem;
  --cp-motion-fast: 120ms;
  --cp-motion-base: 200ms;
  --cp-ease-standard: cubic-bezier(0.2, 0, 0, 1);
  --cp-z-base: 0;
  --cp-z-header: 100;
  --cp-z-popover: 300;
  --cp-z-drawer: 400;
  --cp-z-scrim: 500;
  --cp-z-dialog: 510;
  --cp-z-skip: 1000;
  --cp-button-radius: var(--cp-radius-md);
  --cp-button-height: var(--cp-control-height-md);
  --cp-button-padding-x: var(--cp-space-4);
  --cp-input-radius: var(--cp-radius-md);
  --cp-input-height: var(--cp-control-height-md);
  --cp-input-padding-x: var(--cp-space-3);
  --cp-textarea-min-height: 6rem;
  --cp-chip-radius: var(--cp-radius-pill);
  --cp-chip-padding-x: var(--cp-space-2);
  --cp-card-radius: var(--cp-radius-lg);
  --cp-card-padding: var(--cp-space-4);
  --cp-tile-radius: var(--cp-radius-lg);
  --cp-tile-padding: var(--cp-space-4);
  --cp-table-cell-padding-x: var(--cp-space-3);
  --cp-table-cell-padding-y: var(--cp-space-2);
  --cp-banner-radius: var(--cp-radius-md);
  --cp-banner-padding: var(--cp-space-3);
  --cp-dialog-radius: var(--cp-radius-lg);
  --cp-dialog-padding: var(--cp-space-6);
  --cp-stepper-gap: var(--cp-space-3);
  --cp-focus-outline: var(--cp-border-width-focus) solid var(--cp-color-focus-ring);
  --cp-skip-bg: var(--cp-color-bg-inverse);
  --cp-skip-text: var(--cp-color-text-inverse);
}

@media (min-width: 768px) {
  :root {
    --cp-gutter: 1.5rem;
  }
}

@media (min-width: 1024px) {
  :root {
    --cp-gutter: 2rem;
    --cp-header-height: 2.5rem;
  }
}

@media (max-width: 767.98px) {
  :root {
    --cp-font-size-h1: 1.5rem;
    --cp-font-size-h2: 1.25rem;
  }
}

@media (prefers-reduced-motion: reduce) {
  :root {
    --cp-motion-fast: 0ms;
    --cp-motion-base: 0ms;
  }
}
`;

function indentBlock(cssText) {
  return cssText
    .trimEnd()
    .split('\n')
    .map((line) => (line.length ? `  ${line}` : line))
    .join('\n');
}

const systemSelector = ':root:not([data-theme="light"]):not([data-theme="dark"])';
const tokensCss = [
  '/* CivicPulse design tokens (DESIGN §7–§10). Colour values calculated (DA-02). */',
  '/* Generated by scripts/generate-tokens.mjs (npm run generate:tokens). Do not edit by hand. */',
  shared,
  block('[data-theme="light"]', light),
  block('[data-theme="dark"]', dark),
  '@media (prefers-color-scheme: light) {',
  indentBlock(block(systemSelector, light)),
  '}',
  '@media (prefers-color-scheme: dark) {',
  indentBlock(block(systemSelector, dark)),
  '}',
  '',
].join('\n');

async function writeFormatted(filePath, text) {
  const options = (await prettier.resolveConfig(filePath)) ?? {};
  const formatted = await prettier.format(text, { ...options, filepath: filePath });
  fs.writeFileSync(filePath, formatted);
  return formatted;
}

const tokensPath = path.join(root, 'src', 'styles', 'tokens.css');
fs.mkdirSync(path.dirname(tokensPath), { recursive: true });
await writeFormatted(tokensPath, tokensCss);

const colorTokens = Object.keys(light).filter((k) => k.startsWith('--cp-color-'));
await writeFormatted(
  path.join(root, 'src', 'app', 'core', 'design-tokens.colors.ts'),
  `/** Colour token names from DESIGN §10.1 — both themes must define each. */\n` +
    `export const CP_COLOR_TOKENS = ${JSON.stringify(colorTokens, null, 2)} as const;\n`,
);

console.log('wrote src/styles/tokens.css; colour tokens:', colorTokens.length);
