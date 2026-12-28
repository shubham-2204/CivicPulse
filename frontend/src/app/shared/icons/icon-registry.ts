import {
  CATEGORY_SVG_SHAPES,
  type CategoryIconSlug,
  type CpCategoryIconName,
} from './category-icons';

/**
 * Own SVG icon family.
 * Structured elements only — no third-party pack, no data: URLs, no [innerHTML].
 */
export const CP_UI_ICON_NAMES = [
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
  'nav-home',
  'nav-grid',
  'nav-plus',
  'nav-list',
  'nav-docs',
  'nav-docs-search',
  'nav-map',
  'nav-chart',
  'nav-person',
  'nav-people',
  'nav-dashboard',
  'nav-clipboard',
  'nav-sign-out',
  'phone',
  'lock',
  'reload',
  'theme',
] as const;

export const CP_CATEGORY_ICON_NAMES = (Object.keys(CATEGORY_SVG_SHAPES) as CategoryIconSlug[]).map(
  (slug): CpCategoryIconName => `cat-${slug}`,
);

export const CP_ICON_NAMES = [...CP_UI_ICON_NAMES, ...CP_CATEGORY_ICON_NAMES] as const;

export type CpUiIconName = (typeof CP_UI_ICON_NAMES)[number];
export type CpIconName = CpUiIconName | CpCategoryIconName;

export interface CpIconNode {
  tag: 'path' | 'circle' | 'rect';
  attrs: Record<string, string | number>;
}

const stroke = {
  fill: 'none',
  stroke: 'currentColor',
  'stroke-width': 2,
} as const;

const categoryStroke = {
  fill: 'none',
  stroke: 'currentColor',
  'stroke-width': 2,
  'stroke-linecap': 'round',
  'stroke-linejoin': 'round',
} as const;

const priorityBarStroke = {
  ...stroke,
  'stroke-linecap': 'round',
} as const;

const priorityTrackStroke = {
  ...priorityBarStroke,
  opacity: 0.25,
} as const;

const priorityBars = ['M6 19V11', 'M12 19V8', 'M18 19V5'] as const;

function buildPriorityIconNodes(activeBars: 1 | 2 | 3): readonly CpIconNode[] {
  const active: CpIconNode = {
    tag: 'path',
    attrs: { d: priorityBars.slice(0, activeBars).join(''), ...priorityBarStroke },
  };
  const inactiveBars = priorityBars.slice(activeBars);
  if (inactiveBars.length === 0) {
    return [active];
  }
  return [active, { tag: 'path', attrs: { d: inactiveBars.join(''), ...priorityTrackStroke } }];
}

function buildCategoryIconNodes(): Record<CpCategoryIconName, readonly CpIconNode[]> {
  const entries: [CpCategoryIconName, readonly CpIconNode[]][] = [];
  for (const [slug, shape] of Object.entries(CATEGORY_SVG_SHAPES) as [
    CategoryIconSlug,
    (typeof CATEGORY_SVG_SHAPES)[CategoryIconSlug],
  ][]) {
    const nodes: CpIconNode[] = [
      ...shape.paths.map((d): CpIconNode => ({
        tag: 'path',
        attrs: { d, ...categoryStroke },
      })),
      ...(shape.circles ?? []).map((c): CpIconNode => ({
        tag: 'circle',
        attrs: { cx: c.cx, cy: c.cy, r: c.r, ...categoryStroke },
      })),
    ];
    entries.push([`cat-${slug}`, nodes]);
  }
  return Object.fromEntries(entries) as Record<CpCategoryIconName, readonly CpIconNode[]>;
}

/** 24x24 viewBox nodes (stroke icons use currentColor). */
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
  'priority-high': buildPriorityIconNodes(3),
  'priority-medium': buildPriorityIconNodes(2),
  'priority-low': buildPriorityIconNodes(1),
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
  'nav-home': [
    {
      tag: 'path',
      attrs: { d: 'M4 11l8-7 8 7v8a1 1 0 0 1-1 1h-4v-5h-6v5H5a1 1 0 0 1-1-1v-8z', ...stroke },
    },
  ],
  'nav-grid': [
    { tag: 'path', attrs: { d: 'M5 5h6v6H5zM13 5h6v6h-6zM5 13h6v6H5zM13 13h6v6h-6z', ...stroke } },
  ],
  'nav-plus': [
    { tag: 'circle', attrs: { cx: 12, cy: 12, r: 8, ...stroke } },
    { tag: 'path', attrs: { d: 'M12 8v8M8 12h8', ...stroke, 'stroke-linecap': 'round' } },
  ],
  'nav-list': [
    {
      tag: 'path',
      attrs: {
        d: 'M8 7h12M8 12h12M8 17h12M5 7h.01M5 12h.01M5 17h.01',
        ...stroke,
        'stroke-linecap': 'round',
      },
    },
  ],
  'nav-docs': [
    { tag: 'path', attrs: { d: 'M7 4h8l4 4v12H7z', ...stroke } },
    { tag: 'path', attrs: { d: 'M11 4v4h4', ...stroke } },
  ],
  'nav-docs-search': [
    { tag: 'path', attrs: { d: 'M7 4h7l3 3v5', ...stroke } },
    { tag: 'circle', attrs: { cx: 14, cy: 15, r: 3.5, ...stroke } },
    { tag: 'path', attrs: { d: 'M16.5 17.5L20 21', ...stroke, 'stroke-linecap': 'round' } },
  ],
  'nav-map': [{ tag: 'path', attrs: { d: 'M4 7l5-2 6 2 5-2v12l-5 2-6-2-5 2z', ...stroke } }],
  'nav-chart': [
    {
      tag: 'path',
      attrs: { d: 'M5 19V10M12 19V5M19 19v-7', ...stroke, 'stroke-linecap': 'round' },
    },
  ],
  'nav-person': [
    { tag: 'circle', attrs: { cx: 12, cy: 8, r: 3.5, ...stroke } },
    { tag: 'path', attrs: { d: 'M5 19c1.5-3.5 4-5 7-5s5.5 1.5 7 5', ...stroke } },
  ],
  'nav-people': [
    { tag: 'circle', attrs: { cx: 9, cy: 9, r: 3, ...stroke } },
    { tag: 'circle', attrs: { cx: 16, cy: 10, r: 2.5, ...stroke } },
    {
      tag: 'path',
      attrs: { d: 'M3 19c1-3 3-4.5 6-4.5S14 16 15 19M14 19c.5-2 2-3 4-3s2.5.8 3 2', ...stroke },
    },
  ],
  'nav-dashboard': [
    { tag: 'path', attrs: { d: 'M5 5h6v6H5zM13 5h6v4h-6zM5 13h4v6H5zM11 13h8v6h-8z', ...stroke } },
  ],
  'nav-clipboard': [
    { tag: 'path', attrs: { d: 'M9 4h6v2H9zM8 6h8v14H8z', ...stroke } },
    { tag: 'path', attrs: { d: 'M11 12l1.5 1.5L16 10', ...stroke } },
  ],
  'nav-sign-out': [
    {
      tag: 'path',
      attrs: {
        d: 'M10 5H6v14h4M14 12H8M14 12l3-3M14 12l3 3',
        ...stroke,
        'stroke-linecap': 'round',
      },
    },
  ],
  phone: [
    {
      tag: 'path',
      attrs: {
        d: 'M7 4h4l2 4-2 1a10 10 0 0 0 4 4l1-2 4 2v4a2 2 0 0 1-2 2A14 14 0 0 1 5 6a2 2 0 0 1 2-2z',
        ...stroke,
      },
    },
  ],
  lock: [
    { tag: 'rect', attrs: { x: 6, y: 10, width: 12, height: 10, rx: 2, ...stroke } },
    { tag: 'path', attrs: { d: 'M9 10V7a3 3 0 0 1 6 0v3', ...stroke } },
  ],
  reload: [
    {
      tag: 'path',
      attrs: { d: 'M20 12a8 8 0 1 1-2.3-5.6M20 4v5h-5', ...stroke, 'stroke-linecap': 'round' },
    },
  ],
  theme: [
    { tag: 'circle', attrs: { cx: 12, cy: 12, r: 4, ...stroke } },
    {
      tag: 'path',
      attrs: {
        d: 'M12 3v2M12 19v2M4.9 4.9l1.4 1.4M17.7 17.7l1.4 1.4M3 12h2M19 12h2M4.9 19.1l1.4-1.4M17.7 6.3l1.4-1.4',
        ...stroke,
        'stroke-linecap': 'round',
      },
    },
  ],
  ...buildCategoryIconNodes(),
};
