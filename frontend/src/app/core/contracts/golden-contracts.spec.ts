import { loadGoldenJson } from '../../../testing/golden';
import type {
  AdminComplaintsPage,
  AdminDashboardTiles,
  AdminDashboardView,
  DepartmentWorkloadItem,
  ZoneCountItem,
  TopServiceItem,
} from './admin';
import type { CatalogueCategory, CatalogueDepartment, CatalogueView } from './catalogue';
import type {
  CommunityAreaView,
  CommunityCardView,
  CommunityIssueSummaryView,
  CommunityListView,
} from './community';
import type {
  CategoryRef,
  ComplaintDetailView,
  ComplaintListItem,
  DepartmentRef,
  EvidenceItem,
  MyComplaintsView,
  PageResult,
  StatusCounts,
  TimelineEventItem,
} from './complaints';
import type { InsightsCategoryCount, InsightsView } from './insights';
import type { OfficerDashboardTiles, OfficerDashboardView } from './officer';
import type { ApiProblem } from './problem';
import type { PublicStatisticsView, PublicTimelineItem, PublicTrackingView } from './public';
import type {
  SessionCityView,
  SessionLimitsView,
  SessionMapLayerView,
  SessionMapsView,
  SessionPreferencesView,
  SessionUserView,
  SessionView,
} from './session';

/**
 * TD-43 / IMP-166: every golden snapshot written by the integration tests must carry exactly the
 * properties of its hand-written interface. Each key map is typed `Record<keyof T, true>`, so an
 * interface change fails type-checking and a snapshot change fails the key comparison.
 */
type Keys<T> = Record<keyof T, true>;

function expectKeys<T extends object>(value: T, keys: Keys<T>): void {
  expect(Object.keys(value).sort()).toEqual(Object.keys(keys).sort());
}

function expectEachKeys<T extends object>(values: T[], keys: Keys<T>): void {
  for (const value of values) {
    expectKeys(value, keys);
  }
}

const categoryRefKeys = { id: true, code: true, name: true } satisfies Keys<CategoryRef>;
const departmentRefKeys = { id: true, code: true, name: true } satisfies Keys<DepartmentRef>;
const statusCountKeys = {
  REPORTED: true,
  ASSIGNED: true,
  IN_PROGRESS: true,
  RESOLVED: true,
  CLOSED: true,
  REJECTED: true,
} satisfies Keys<StatusCounts>;
const listItemKeys = {
  id: true,
  reference: true,
  title: true,
  address: true,
  status: true,
  overdue: true,
  dueAt: true,
  createdAt: true,
  updatedAt: true,
  category: true,
  department: true,
  zoneCode: true,
  anonymous: true,
  assignedOfficerName: true,
} satisfies Keys<ComplaintListItem>;
const pageKeys = {
  items: true,
  page: true,
  pageSize: true,
  totalItems: true,
  totalPages: true,
} satisfies Keys<PageResult<ComplaintListItem>>;
const detailKeys = {
  ...listItemKeys,
  description: true,
  latitude: true,
  longitude: true,
  reportedBy: true,
  resolvedAt: true,
  closedAt: true,
  evidence: true,
  timeline: true,
  actions: true,
} satisfies Keys<ComplaintDetailView>;
const evidenceKeys = {
  id: true,
  purpose: true,
  contentType: true,
  width: true,
  height: true,
  createdAt: true,
  url: true,
} satisfies Keys<EvidenceItem>;
const timelineKeys = {
  id: true,
  eventCode: true,
  toStatus: true,
  note: true,
  noteKind: true,
  subjectName: true,
  actorName: true,
  actorIsAnonymous: true,
  createdAt: true,
} satisfies Keys<TimelineEventItem>;
const cardKeys = {
  complaintId: true,
  reference: true,
  title: true,
  category: true,
  address: true,
  zoneCode: true,
  status: true,
  progressPercent: true,
  reporterCount: true,
  supporterCount: true,
  priority: true,
  distanceMeters: true,
  latitude: true,
  longitude: true,
  mine: true,
  supportedByMe: true,
} satisfies Keys<CommunityCardView>;
const publicTimelineKeys = {
  eventCode: true,
  status: true,
  at: true,
} satisfies Keys<PublicTimelineItem>;
const workloadKeys = {
  department: true,
  open: true,
  overdue: true,
  closed: true,
} satisfies Keys<DepartmentWorkloadItem>;
const zoneCountKeys = { zoneCode: true, count: true } satisfies Keys<ZoneCountItem>;
const insightsKeys = {
  scope: true,
  statusCounts: true,
  overdueCount: true,
  zonesWithComplaints: true,
  averageHoursToClosure: true,
  byCategory: true,
  byZone: true,
  departmentWorkload: true,
} satisfies Keys<InsightsView>;
const problemKeys = {
  type: true,
  title: true,
  status: true,
  detail: true,
  instance: true,
  code: true,
  traceId: true,
  errors: true,
} satisfies Keys<ApiProblem>;
const sessionKeys = {
  authenticated: true,
  sessionExpired: true,
  user: true,
  preferences: true,
  city: true,
  maps: true,
  limits: true,
  demo: true,
} satisfies Keys<SessionView>;
const mapLayerKeys = {
  urlTemplate: true,
  attribution: true,
  maxZoom: true,
} satisfies Keys<SessionMapLayerView>;
const limitsKeys = {
  titleMinLength: true,
  titleMaxLength: true,
  descriptionMinLength: true,
  descriptionMaxLength: true,
  addressMinLength: true,
  addressMaxLength: true,
  noteMinLength: true,
  noteMaxLength: true,
  pageSize: true,
  pageMax: true,
  csvMaxRows: true,
  communityWindow: true,
  communityIssuesMax: true,
  openWorkMax: true,
  photoMaxBytes: true,
  photoMaxSidePixels: true,
  photoMaxTotalPixels: true,
  radiusKmMin: true,
  radiusKmMax: true,
  radiusKmDefault: true,
  duplicateSuggestionRadiusMeters: true,
  duplicateLinkRadiusMeters: true,
  sessionMinutes: true,
  passwordMinLength: true,
  passwordMaxLength: true,
  passwordMaxUtf8Bytes: true,
  zoneRadiusMeters: true,
  reverseFallbackRadiusMeters: true,
  earthRadiusMeters: true,
} satisfies Keys<SessionLimitsView>;

function expectSession(session: SessionView): void {
  expectKeys(session, sessionKeys);
  expectKeys<SessionPreferencesView>(session.preferences, { language: true, theme: true });
  expectKeys<SessionCityView>(session.city, { name: true, centre: true, defaultRadiusKm: true });
  expectKeys(session.city.centre, { lat: true, lon: true });
  expectKeys<SessionMapsView>(session.maps, { street: true, satellite: true });
  expectKeys(session.maps.street, mapLayerKeys);
  expectKeys(session.maps.satellite, mapLayerKeys);
  expectKeys(session.limits, limitsKeys);
  expect(session.demo).toBeNull();
}

function expectListItems(items: ComplaintListItem[]): void {
  expectEachKeys(items, listItemKeys);
  expectEachKeys(
    items.map((item) => item.category),
    categoryRefKeys,
  );
  expectEachKeys(
    items.map((item) => item.department),
    departmentRefKeys,
  );
}

function expectDetail(detail: ComplaintDetailView): void {
  expectKeys(detail, detailKeys);
  expectKeys(detail.category, categoryRefKeys);
  expectKeys(detail.department, departmentRefKeys);
  expectEachKeys(detail.evidence, evidenceKeys);
  expectEachKeys(detail.timeline, timelineKeys);
}

function withoutKey<T extends object, K extends keyof T>(keys: Keys<T>, key: K): Keys<Omit<T, K>> {
  const copy: Partial<Keys<T>> = { ...keys };
  delete copy[key];
  return copy as Keys<Omit<T, K>>;
}

describe('golden contract fixtures (TD-43)', () => {
  it('catalogue.get matches CatalogueView', () => {
    const catalogue = loadGoldenJson<CatalogueView>('catalogue.get');
    expectKeys(catalogue, { departments: true, categories: true });
    expectEachKeys<CatalogueDepartment>(catalogue.departments, {
      id: true,
      code: true,
      name: true,
      enabled: true,
    });
    expectEachKeys<CatalogueCategory>(catalogue.categories, {
      id: true,
      code: true,
      name: true,
      departmentId: true,
      targetHours: true,
      iconCode: true,
    });
  });

  it('me.complaints.get matches MyComplaintsView', () => {
    const view = loadGoldenJson<MyComplaintsView>('me.complaints.get');
    expectKeys(view, { page: true, counts: true });
    expectKeys(view.page, pageKeys);
    expectKeys(view.counts, statusCountKeys);
    expectListItems(view.page.items);
    expect(view.page.pageSize).toBe(10);
  });

  it('admin.complaints.get matches AdminComplaintsPage and names the assigned officer', () => {
    const page = loadGoldenJson<AdminComplaintsPage>('admin.complaints.get');
    expectKeys(page, pageKeys);
    expectListItems(page.items);
    expect(page.items.some((item) => item.assignedOfficerName !== null)).toBe(true);
  });

  it('complaint.detail.get matches ComplaintDetailView for the owner', () => {
    const detail = loadGoldenJson<ComplaintDetailView>('complaint.detail.get');
    expectDetail(detail);
    expect(detail.reportedBy).toBe('YOU');
  });

  it('complaint.detail.closed.get matches ComplaintDetailView with closure fields set', () => {
    const detail = loadGoldenJson<ComplaintDetailView>('complaint.detail.closed.get');
    expectDetail(detail);
    expect(detail.status).toBe('CLOSED');
    expect(detail.resolvedAt).not.toBeNull();
    expect(detail.closedAt).not.toBeNull();
    expect(detail.evidence.map((item) => item.purpose)).toEqual(['ORIGINAL', 'REPAIR']);
  });

  it('community.map.get matches CommunityListView', () => {
    const view = loadGoldenJson<CommunityListView>('community.map.get');
    expectKeys(view, { area: true, items: true });
    expectKeys<CommunityAreaView>(view.area, {
      lat: true,
      lon: true,
      radiusKm: true,
      source: true,
    });
    expectEachKeys(view.items, cardKeys);
    expect(view.items.some((card) => card.mine)).toBe(true);
  });

  it('community.issue.get matches CommunityIssueSummaryView without identity', () => {
    const summary = loadGoldenJson<CommunityIssueSummaryView>('community.issue.get');
    expectKeys(summary, {
      ...cardKeys,
      createdAt: true,
      publicTimeline: true,
      canOpenFullReport: true,
      canSupport: true,
    });
    expectEachKeys(summary.publicTimeline, publicTimelineKeys);
  });

  it('insights.citizen.get matches InsightsView without departmentWorkload', () => {
    const insights = loadGoldenJson<InsightsView>('insights.citizen.get');
    expectKeys<Omit<InsightsView, 'departmentWorkload'>>(
      insights,
      withoutKey(insightsKeys, 'departmentWorkload'),
    );
    expectKeys(insights.statusCounts, statusCountKeys);
    expectEachKeys<InsightsCategoryCount>(insights.byCategory, { category: true, count: true });
    expectEachKeys(insights.byZone, zoneCountKeys);
    expect(insights.scope).toBe('OWN');
  });

  it('insights.admin.get matches InsightsView with departmentWorkload', () => {
    const insights = loadGoldenJson<InsightsView>('insights.admin.get');
    expectKeys(insights, insightsKeys);
    expectEachKeys(insights.departmentWorkload ?? [], workloadKeys);
    expect(insights.scope).toBe('ALL');
  });

  it('admin.dashboard.get matches AdminDashboardView', () => {
    const view = loadGoldenJson<AdminDashboardView>('admin.dashboard.get');
    expectKeys(view, {
      tiles: true,
      awaitingReview: true,
      departmentWorkload: true,
      overdue: true,
      overdueTotal: true,
      byZone: true,
      topServices: true,
    });
    expectKeys<AdminDashboardTiles>(view.tiles, {
      all: true,
      awaitingReview: true,
      assignedOrInProgress: true,
      overdue: true,
      verifiedClosed: true,
      averageHoursToClosure: true,
      activeOfficers: true,
    });
    expectListItems(view.awaitingReview);
    expectListItems(view.overdue);
    expectEachKeys(view.departmentWorkload, workloadKeys);
    expectEachKeys(view.byZone, zoneCountKeys);
    expectEachKeys<TopServiceItem>(view.topServices, { category: true, count: true });
  });

  it('officer.dashboard.get matches OfficerDashboardView', () => {
    const view = loadGoldenJson<OfficerDashboardView>('officer.dashboard.get');
    expectKeys(view, { tiles: true, needsAttention: true, latest: true });
    expectKeys<OfficerDashboardTiles>(view.tiles, {
      newAssignments: true,
      inProgress: true,
      awaitingCitizenCheck: true,
      overdue: true,
      verifiedClosed: true,
      averageHoursToClosure: true,
    });
    expectListItems(view.needsAttention);
    expectListItems(view.latest);
  });

  it('public.statistics.get matches PublicStatisticsView', () => {
    const stats = loadGoldenJson<PublicStatisticsView>('public.statistics.get');
    expectKeys(stats, {
      total: true,
      awaitingReview: true,
      beingWorkedOn: true,
      resolved: true,
      resolvedPercent: true,
      averageHoursToClosure: true,
      categoryCount: true,
      zoneCount: true,
    });
  });

  it('public.tracking.get matches PublicTrackingView without identity or notes', () => {
    const tracking = loadGoldenJson<PublicTrackingView>('public.tracking.get');
    expectKeys(tracking, {
      reference: true,
      title: true,
      category: true,
      department: true,
      status: true,
      zoneCode: true,
      address: true,
      createdAt: true,
      dueAt: true,
      overdue: true,
      updatedAt: true,
      timeline: true,
    });
    expectKeys(tracking.category, { name: true });
    expectKeys(tracking.department, { name: true });
    expectEachKeys(tracking.timeline, publicTimelineKeys);
  });

  it('problem.report-not-found matches ApiProblem without field errors', () => {
    const problem = loadGoldenJson<ApiProblem>('problem.report-not-found');
    expectKeys<Omit<ApiProblem, 'errors'>>(problem, withoutKey(problemKeys, 'errors'));
    expect(problem.code).toBe('REPORT_NOT_FOUND');
    expect(problem.status).toBe(404);
  });

  it('problem.validation matches ApiProblem with field errors', () => {
    const problem = loadGoldenJson<ApiProblem>('problem.validation');
    expectKeys(problem, problemKeys);
    expect(problem.code).toBe('VALIDATION_FAILED');
    expect(problem.errors?.['email']).toEqual(['INVALID_EMAIL']);
  });

  it('session.visitor.get matches SessionView without a user', () => {
    const session = loadGoldenJson<SessionView>('session.visitor.get');
    expectSession(session);
    expect(session.authenticated).toBe(false);
    expect(session.user).toBeNull();
  });

  it('session.citizen.get matches SessionView with a user and no email', () => {
    const session = loadGoldenJson<SessionView>('session.citizen.get');
    expectSession(session);
    expect(session.authenticated).toBe(true);
    expectKeys<SessionUserView>(session.user!, {
      displayName: true,
      role: true,
      landingPath: true,
    });
    expect(session.user?.role).toBe('CITIZEN');
  });
});
