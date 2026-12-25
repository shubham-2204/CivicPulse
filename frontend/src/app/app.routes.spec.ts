import { signal, type Type } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import {
  provideRouter,
  Router,
  UrlTree,
  type ActivatedRouteSnapshot,
  type CanActivateFn,
  type Route,
  type RouterStateSnapshot,
  type Routes,
} from '@angular/router';
import { routes } from './app.routes';
import { SessionService } from './core/session/session.service';
import { AccountPageComponent } from './features/account/account-page.component';
import { AdminDashboardPageComponent } from './features/admin/admin-dashboard-page.component';
import { AdminReportsPageComponent } from './features/admin/admin-reports-page.component';
import { OfficersPageComponent } from './features/admin/officers-page.component';
import { RegisterPageComponent } from './features/auth/register-page.component';
import { SignInPageComponent } from './features/auth/sign-in-page.component';
import { CommunityIssuePageComponent } from './features/community/community-issue-page.component';
import { CommunityPageComponent } from './features/community/community-page.component';
import { ComplaintDetailPageComponent } from './features/complaints/complaint-detail-page.component';
import { MyReportsPageComponent } from './features/complaints/my-reports-page.component';
import { ErrorPageComponent } from './features/errors/error-page.component';
import { InsightsPageComponent } from './features/insights/insights-page.component';
import { OfficerDashboardPageComponent } from './features/officer/officer-dashboard-page.component';
import { OfficerWorkPageComponent } from './features/officer/officer-work-page.component';
import { HomePageComponent } from './features/public/home-page.component';
import { TrackPageComponent } from './features/public/track-page.component';
import { ReportPageComponent } from './features/reporting/report-page.component';

describe('app routes (IMP-089)', () => {
  it('declares prefix loaders and explicit paths, with the fallback last', () => {
    expect(routes.some((route) => route.path === '' && route.loadChildren)).toBe(false);
    expect(routes.at(-1)?.path).toBe('**');
    expect(routes.find((route) => route.path === 'community')?.loadChildren).toBeTypeOf('function');
    expect(routes.find((route) => route.path === 'admin')?.loadChildren).toBeTypeOf('function');
    expect(routes.find((route) => route.path === 'officer')?.loadChildren).toBeTypeOf('function');
    expect(routes.find((route) => route.path === 'error')?.loadChildren).toBeTypeOf('function');
  });

  it('covers every TRD §7.2 path', async () => {
    const configured = new Set(
      (await featureRoutes()).map((route) => {
        if (route.path === '' || route.path === undefined) {
          return '/';
        }
        if (route.path === '**') {
          return '**';
        }
        return `/${route.path}`;
      }),
    );

    for (const path of EXPECTED_ROUTE_PATHS) {
      expect(configured.has(path), path).toBe(true);
    }
  });
});

type Caller = 'visitor' | 'expired' | 'citizen' | 'officer' | 'administrator';

interface RouteSignature {
  path: string;
  component: Type<unknown> | undefined;
  data: Record<string, unknown> | undefined;
  access: Record<Caller, string>;
}

const CALLERS: Caller[] = ['visitor', 'expired', 'citizen', 'officer', 'administrator'];

const LANDING: Record<Caller, string> = {
  visitor: '/',
  expired: '/',
  citizen: '/community',
  officer: '/officer/dashboard',
  administrator: '/admin/dashboard',
};

const ROLE: Record<Caller, string | null> = {
  visitor: null,
  expired: null,
  citizen: 'CITIZEN',
  officer: 'OFFICER',
  administrator: 'ADMINISTRATOR',
};

const OPEN = access('allow', 'allow', 'allow', 'allow', 'allow');
const SIGNED_IN = access('/sign-in', '/sign-in?expired=1', 'allow', 'allow', 'allow');
const VISITOR_ONLY = access(
  'allow',
  'allow',
  '/community',
  '/officer/dashboard',
  '/admin/dashboard',
);
const CITIZEN_ONLY = roleOnly('citizen');
const OFFICER_ONLY = roleOnly('officer');
const ADMINISTRATOR_ONLY = roleOnly('administrator');

function access(
  visitor: string,
  expired: string,
  citizen: string,
  officer: string,
  administrator: string,
): Record<Caller, string> {
  return { visitor, expired, citizen, officer, administrator };
}

function roleOnly(role: 'citizen' | 'officer' | 'administrator'): Record<Caller, string> {
  const wrong = '/error/wrong-role';
  return {
    visitor: '/sign-in',
    expired: '/sign-in?expired=1',
    citizen: role === 'citizen' ? 'allow' : wrong,
    officer: role === 'officer' ? 'allow' : wrong,
    administrator: role === 'administrator' ? 'allow' : wrong,
  };
}

const EXPECTED_ROUTE_PATHS = [
  '/',
  '/track',
  '/track/:reference',
  '/register',
  '/sign-in',
  '/report',
  '/reports',
  '/complaints/:id',
  '/community',
  '/community/map',
  '/community/issues/:id',
  '/insights',
  '/admin/dashboard',
  '/admin/reports',
  '/admin/officers',
  '/officer/dashboard',
  '/officer/work',
  '/account',
  '/error/:kind',
  '**',
] as const;

const EXPECTED: RouteSignature[] = [
  { path: '', component: HomePageComponent, data: undefined, access: OPEN },
  {
    path: 'track',
    component: TrackPageComponent,
    data: undefined,
    access: OPEN,
  },
  {
    path: 'track/:reference',
    component: TrackPageComponent,
    data: undefined,
    access: OPEN,
  },
  {
    path: 'register',
    component: RegisterPageComponent,
    data: undefined,
    access: VISITOR_ONLY,
  },
  {
    path: 'sign-in',
    component: SignInPageComponent,
    data: undefined,
    access: VISITOR_ONLY,
  },
  {
    path: 'report',
    component: ReportPageComponent,
    data: undefined,
    access: CITIZEN_ONLY,
  },
  {
    path: 'reports',
    component: MyReportsPageComponent,
    data: undefined,
    access: CITIZEN_ONLY,
  },
  {
    path: 'complaints/:id',
    component: ComplaintDetailPageComponent,
    data: undefined,
    access: SIGNED_IN,
  },
  { path: 'community', component: CommunityPageComponent, data: undefined, access: SIGNED_IN },
  {
    path: 'community/map',
    component: CommunityPageComponent,
    data: undefined,
    access: SIGNED_IN,
  },
  {
    path: 'community/issues/:id',
    component: CommunityIssuePageComponent,
    data: undefined,
    access: SIGNED_IN,
  },
  {
    path: 'community/**',
    component: ErrorPageComponent,
    data: { kind: 'page-not-found' },
    access: OPEN,
  },
  {
    path: 'insights',
    component: InsightsPageComponent,
    data: undefined,
    access: SIGNED_IN,
  },
  {
    path: 'admin/dashboard',
    component: AdminDashboardPageComponent,
    data: undefined,
    access: ADMINISTRATOR_ONLY,
  },
  {
    path: 'admin/reports',
    component: AdminReportsPageComponent,
    data: undefined,
    access: ADMINISTRATOR_ONLY,
  },
  {
    path: 'admin/officers',
    component: OfficersPageComponent,
    data: undefined,
    access: ADMINISTRATOR_ONLY,
  },
  {
    path: 'admin/**',
    component: ErrorPageComponent,
    data: { kind: 'page-not-found' },
    access: OPEN,
  },
  {
    path: 'officer/dashboard',
    component: OfficerDashboardPageComponent,
    data: undefined,
    access: OFFICER_ONLY,
  },
  {
    path: 'officer/work',
    component: OfficerWorkPageComponent,
    data: undefined,
    access: OFFICER_ONLY,
  },
  {
    path: 'officer/**',
    component: ErrorPageComponent,
    data: { kind: 'page-not-found' },
    access: OPEN,
  },
  {
    path: 'account',
    component: AccountPageComponent,
    data: undefined,
    access: SIGNED_IN,
  },
  { path: 'error/:kind', component: ErrorPageComponent, data: undefined, access: OPEN },
  {
    path: 'error/**',
    component: ErrorPageComponent,
    data: { kind: 'page-not-found' },
    access: OPEN,
  },
  {
    path: '**',
    component: ErrorPageComponent,
    data: { kind: 'page-not-found' },
    access: OPEN,
  },
];

function joinPath(prefix: string, path: string | undefined): string {
  if (!path) {
    return prefix;
  }
  if (path === '**') {
    return prefix ? `${prefix}/**` : '**';
  }
  return prefix ? `${prefix}/${path}` : path;
}

async function featureRoutes(table: Routes = routes, prefix = ''): Promise<Route[]> {
  const flattened: Route[] = [];
  for (const route of table) {
    const path = joinPath(prefix, route.path);
    if (route.loadChildren) {
      const children = (await route.loadChildren()) as Routes;
      flattened.push(...(await featureRoutes(children, path)));
      continue;
    }
    if (route.children) {
      flattened.push(...(await featureRoutes(route.children, path)));
      continue;
    }
    flattened.push({ ...route, path });
  }
  return flattened;
}

async function resolveComponent(route: Route): Promise<Type<unknown> | undefined> {
  return route.component ?? ((await route.loadComponent?.()) as Type<unknown> | undefined);
}

function useCaller(caller: Caller): void {
  TestBed.resetTestingModule();
  TestBed.configureTestingModule({
    providers: [
      provideRouter([]),
      {
        provide: SessionService,
        useValue: {
          authenticated: signal(ROLE[caller] !== null),
          sessionExpired: signal(caller === 'expired'),
          user: signal(ROLE[caller] === null ? null : { role: ROLE[caller] }),
          landingPath: signal(LANDING[caller]),
        },
      },
    ],
  });
}

function guardOutcome(route: Route): string {
  const router = TestBed.inject(Router);
  for (const guard of (route.canActivate ?? []) as CanActivateFn[]) {
    const result = TestBed.runInInjectionContext(() =>
      guard({} as ActivatedRouteSnapshot, {} as RouterStateSnapshot),
    );
    if (result instanceof UrlTree) {
      return router.serializeUrl(result);
    }
    if (result !== true) {
      return String(result);
    }
  }
  return 'allow';
}

describe('app route table behaviour', () => {
  it('maps every path to the same component, data and guard outcome per caller', async () => {
    const configured = await featureRoutes();
    const actual: RouteSignature[] = [];
    for (const route of configured) {
      const accessByCaller = {} as Record<Caller, string>;
      for (const caller of CALLERS) {
        useCaller(caller);
        accessByCaller[caller] = guardOutcome(route);
      }
      actual.push({
        path: route.path ?? '',
        component: await resolveComponent(route),
        data: route.data,
        access: accessByCaller,
      });
    }

    expect(actual).toEqual(EXPECTED);
  });
});
