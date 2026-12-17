/**
 * Own SVG icon family (C-52, DO-07 provisional).
 * Structured elements only — no third-party pack, no data: URLs, no [innerHTML].
 */
export const CP_ICON_NAMES = [
  'status-reported',
  'status-assigned',
  'status-in-progress',
  'status-resolved',
  'status-closed',
  'status-rejected',
  'overdue',
  'priority-high',
  'priority-medium',
  'priority-low',
  'check',
  'info',
  'warning',
  'error',
  'search',
  'clear',
  'chevron-down',
  'chevron-left',
  'chevron-right',
  'eye',
  'eye-off',
  'spinner',
  'menu',
  'close',
] as const;

export type CpIconName = (typeof CP_ICON_NAMES)[number];

export interface CpIconNode {
  tag: 'path' | 'circle' | 'rect';
  attrs: Record<string, string | number>;
}

const stroke = {
  fill: 'none',
  stroke: 'currentColor',
  'stroke-width': 2,
} as const;

/** 24×24 viewBox nodes (stroke icons use currentColor). */
export const CP_ICON_NODES: Record<CpIconName, readonly CpIconNode[]> = {
  'status-reported': [
    { tag: 'rect', attrs: { x: 4, y: 6, width: 16, height: 12, rx: 2, ...stroke } },
    { tag: 'path', attrs: { d: 'M8 6V5a4 4 0 0 1 8 0v1', ...stroke } },
  ],
  'status-assigned': [
    { tag: 'circle', attrs: { cx: 12, cy: 8, r: 3.5, ...stroke } },
    { tag: 'path', attrs: { d: 'M5 19c1.5-3 4-4.5 7-4.5S17.5 16 19 19', ...stroke } },
    { tag: 'path', attrs: { d: 'M16 11l2 2 4-4', ...stroke } },
  ],
  'status-in-progress': [
    { tag: 'path', attrs: { d: 'M7 18V9l5-3 5 3v9', ...stroke } },
    { tag: 'path', attrs: { d: 'M10 18v-5h4v5', ...stroke } },
  ],
  'status-resolved': [
    { tag: 'circle', attrs: { cx: 12, cy: 12, r: 8, ...stroke } },
    { tag: 'path', attrs: { d: 'M8 12l2.5 2.5L16 9', ...stroke } },
    {
      tag: 'circle',
      attrs: { cx: 12, cy: 12, r: 3, fill: 'none', stroke: 'currentColor', 'stroke-width': 1.5 },
    },
  ],
  'status-closed': [
    { tag: 'circle', attrs: { cx: 12, cy: 12, r: 8, ...stroke } },
    { tag: 'path', attrs: { d: 'M8 12l2.5 2.5L16 9', ...stroke } },
  ],
  'status-rejected': [
    { tag: 'circle', attrs: { cx: 12, cy: 12, r: 8, ...stroke } },
    { tag: 'path', attrs: { d: 'M9 9l6 6M15 9l-6 6', ...stroke } },
  ],
  overdue: [
    { tag: 'circle', attrs: { cx: 12, cy: 13, r: 7, ...stroke } },
    { tag: 'path', attrs: { d: 'M12 10v3l2 2M9 4h6', ...stroke } },
  ],
  'priority-high': [
    {
      tag: 'path',
      attrs: {
        d: 'M6 18V8M12 18V6M18 18V4',
        ...stroke,
        'stroke-linecap': 'round',
      },
    },
  ],
  'priority-medium': [
    {
      tag: 'path',
      attrs: {
        d: 'M6 18V10M12 18V8',
        ...stroke,
        'stroke-linecap': 'round',
      },
    },
  ],
  'priority-low': [
    {
      tag: 'path',
      attrs: {
        d: 'M6 18V12',
        ...stroke,
        'stroke-linecap': 'round',
      },
    },
  ],
  check: [
    { tag: 'circle', attrs: { cx: 12, cy: 12, r: 8, ...stroke } },
    { tag: 'path', attrs: { d: 'M8 12l2.5 2.5L16 9', ...stroke } },
  ],
  info: [
    { tag: 'circle', attrs: { cx: 12, cy: 12, r: 8, ...stroke } },
    {
      tag: 'path',
      attrs: { d: 'M12 11v5M12 8h.01', ...stroke, 'stroke-linecap': 'round' },
    },
  ],
  warning: [
    { tag: 'path', attrs: { d: 'M12 4l9 16H3L12 4z', ...stroke } },
    {
      tag: 'path',
      attrs: { d: 'M12 10v4M12 17h.01', ...stroke, 'stroke-linecap': 'round' },
    },
  ],
  error: [
    { tag: 'path', attrs: { d: 'M8 4h8l4 4v8l-4 4H8l-4-4V8l4-4z', ...stroke } },
    { tag: 'path', attrs: { d: 'M9 9l6 6M15 9l-6 6', ...stroke } },
  ],
  search: [
    { tag: 'circle', attrs: { cx: 11, cy: 11, r: 6, ...stroke } },
    {
      tag: 'path',
      attrs: { d: 'M16 16l4 4', ...stroke, 'stroke-linecap': 'round' },
    },
  ],
  clear: [
    { tag: 'circle', attrs: { cx: 12, cy: 12, r: 8, ...stroke } },
    { tag: 'path', attrs: { d: 'M9 9l6 6M15 9l-6 6', ...stroke } },
  ],
  'chevron-down': [
    {
      tag: 'path',
      attrs: {
        d: 'M6 9l6 6 6-6',
        ...stroke,
        'stroke-linecap': 'round',
        'stroke-linejoin': 'round',
      },
    },
  ],
  'chevron-left': [
    {
      tag: 'path',
      attrs: {
        d: 'M15 6l-6 6 6 6',
        ...stroke,
        'stroke-linecap': 'round',
        'stroke-linejoin': 'round',
      },
    },
  ],
  'chevron-right': [
    {
      tag: 'path',
      attrs: {
        d: 'M9 6l6 6-6 6',
        ...stroke,
        'stroke-linecap': 'round',
        'stroke-linejoin': 'round',
      },
    },
  ],
  eye: [
    { tag: 'path', attrs: { d: 'M2 12s3.5-6 10-6 10 6 10 6-3.5 6-10 6S2 12 2 12z', ...stroke } },
    { tag: 'circle', attrs: { cx: 12, cy: 12, r: 2.5, ...stroke } },
  ],
  'eye-off': [
    {
      tag: 'path',
      attrs: {
        d: 'M3 3l18 18M9.5 9.6A3 3 0 0 0 12 15a3 3 0 0 0 2.4-1.2M6.1 6.3C4 7.8 2.5 10 2 12c0 0 3.5 6 10 6 1.7 0 3.2-.4 4.5-1M14.1 9.1A3 3 0 0 0 12 9c-.4 0-.7.1-1 .2',
        ...stroke,
        'stroke-linecap': 'round',
      },
    },
  ],
  spinner: [
    {
      tag: 'circle',
      attrs: {
        cx: 12,
        cy: 12,
        r: 8,
        fill: 'none',
        stroke: 'currentColor',
        'stroke-width': 2,
        opacity: 0.25,
      },
    },
    {
      tag: 'path',
      attrs: { d: 'M12 4a8 8 0 0 1 8 8', ...stroke, 'stroke-linecap': 'round' },
    },
  ],
  menu: [
    {
      tag: 'path',
      attrs: { d: 'M4 7h16M4 12h16M4 17h16', ...stroke, 'stroke-linecap': 'round' },
    },
  ],
  close: [
    {
      tag: 'path',
      attrs: { d: 'M6 6l12 12M18 6L6 18', ...stroke, 'stroke-linecap': 'round' },
    },
  ],
};
