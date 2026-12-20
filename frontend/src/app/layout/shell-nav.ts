import type { CpIconName } from '../shared/icons/icon-registry';

export type ShellRole = 'VISITOR' | 'CITIZEN' | 'OFFICER' | 'ADMINISTRATOR';

export interface ShellNavItem {
  id: string;
  labelKey: string;
  icon: CpIconName;
  /** Router path, hash link, or null for actions (sign-out). */
  path: string | null;
  action?: 'sign-out';
  /** Visitor report requires sign-in (lock affordance). */
  requiresSignIn?: boolean;
  dividerBefore?: boolean;
}

/** DESIGN §12.1 navigation by role (AF-06 in-page hashes; AF-11 no staff Nearby feed). */
export function navItemsFor(role: ShellRole | null | undefined): ShellNavItem[] {
  switch (role) {
    case 'CITIZEN':
      return [
        { id: 'nearby', labelKey: 'shell.nav.nearby', icon: 'nav-list', path: '/community' },
        { id: 'reports', labelKey: 'shell.nav.myReports', icon: 'nav-docs', path: '/reports' },
        { id: 'report', labelKey: 'shell.nav.report', icon: 'nav-plus', path: '/report' },
        { id: 'map', labelKey: 'shell.nav.map', icon: 'nav-map', path: '/community/map' },
        { id: 'insights', labelKey: 'shell.nav.insights', icon: 'nav-chart', path: '/insights' },
        { id: 'account', labelKey: 'shell.nav.account', icon: 'nav-person', path: '/account' },
        {
          id: 'sign-out',
          labelKey: 'shell.signOut',
          icon: 'nav-sign-out',
          path: null,
          action: 'sign-out',
          dividerBefore: true,
        },
      ];
    case 'OFFICER':
      return [
        {
          id: 'dashboard',
          labelKey: 'shell.nav.dashboard',
          icon: 'nav-dashboard',
          path: '/officer/dashboard',
        },
        { id: 'work', labelKey: 'shell.nav.myWork', icon: 'nav-clipboard', path: '/officer/work' },
        { id: 'map', labelKey: 'shell.nav.map', icon: 'nav-map', path: '/community/map' },
        { id: 'insights', labelKey: 'shell.nav.insights', icon: 'nav-chart', path: '/insights' },
        { id: 'account', labelKey: 'shell.nav.account', icon: 'nav-person', path: '/account' },
        {
          id: 'sign-out',
          labelKey: 'shell.signOut',
          icon: 'nav-sign-out',
          path: null,
          action: 'sign-out',
          dividerBefore: true,
        },
      ];
    case 'ADMINISTRATOR':
      return [
        {
          id: 'dashboard',
          labelKey: 'shell.nav.dashboard',
          icon: 'nav-dashboard',
          path: '/admin/dashboard',
        },
        {
          id: 'all-reports',
          labelKey: 'shell.nav.allReports',
          icon: 'nav-docs-search',
          path: '/admin/reports',
        },
        {
          id: 'officers',
          labelKey: 'shell.nav.officers',
          icon: 'nav-people',
          path: '/admin/officers',
        },
        { id: 'map', labelKey: 'shell.nav.map', icon: 'nav-map', path: '/community/map' },
        { id: 'insights', labelKey: 'shell.nav.insights', icon: 'nav-chart', path: '/insights' },
        { id: 'account', labelKey: 'shell.nav.account', icon: 'nav-person', path: '/account' },
        {
          id: 'sign-out',
          labelKey: 'shell.signOut',
          icon: 'nav-sign-out',
          path: null,
          action: 'sign-out',
          dividerBefore: true,
        },
      ];
    default:
      return [
        { id: 'home', labelKey: 'shell.nav.home', icon: 'nav-home', path: '/' },
        { id: 'services', labelKey: 'shell.nav.services', icon: 'nav-grid', path: '/#services' },
        { id: 'track', labelKey: 'shell.nav.track', icon: 'search', path: '/track' },
        {
          id: 'how',
          labelKey: 'shell.nav.howItWorks',
          icon: 'info',
          path: '/#how-it-works',
        },
        {
          id: 'report',
          labelKey: 'shell.nav.report',
          icon: 'nav-plus',
          path: '/sign-in',
          requiresSignIn: true,
        },
      ];
  }
}

/**
 * A sign-in-required item only points at /sign-in on the way to a page the visitor cannot
 * open yet, so /sign-in is never its own route (DESIGN §12.3).
 */
export function isNavEntryCurrent(item: ShellNavItem, url: string): boolean {
  return !item.requiresSignIn && isNavItemCurrent(item.path, url);
}

/** Exact route match; /community ≠ /community/map (DESIGN §12.3). */
export function isNavItemCurrent(itemPath: string | null, url: string): boolean {
  if (!itemPath || itemPath.includes('#')) {
    return false;
  }
  const path = url.split('?')[0] ?? url;
  if (itemPath === '/') {
    return path === '/';
  }
  // Visitor track keeps current for /track/:reference (DESIGN §12.3).
  if (itemPath === '/track') {
    return path === '/track' || path.startsWith('/track/');
  }
  return path === itemPath;
}
