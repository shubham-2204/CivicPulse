import { HttpClient, HttpContext, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { httpParams } from './http-params';
import type {
  AdminComplaintsPage,
  AdminDashboardView,
  OfficerListItem,
  OfficerListResult,
} from '../contracts/admin';
import type { OfficerComplaintsPage, OfficerDashboardView } from '../contracts/officer';
import type { CatalogueView } from '../contracts/catalogue';
import type {
  CommunityIssueSummaryView,
  CommunityListView,
  CommunitySupportResult,
} from '../contracts/community';
import type {
  AddressSearchView,
  LocalitySearchView,
  ReverseGeocodeView,
  ZonesView,
} from '../contracts/locations';
import type {
  ComplaintActionResult,
  ComplaintDetailView,
  DeletedComplaintListItem,
  MyComplaintsView,
  PageResult,
  SimilarComplaintsView,
  SubmitComplaintResult,
} from '../contracts/complaints';
import type { AppLanguage, ThemeChoice } from '../contracts/domain';
import type { InsightsView } from '../contracts/insights';
import type { ProfileView, UpdateProfileBody } from '../contracts/profile';
import type { PublicStatisticsView, PublicTrackingView } from '../contracts/public';
import type { LoginResponse, SessionView } from '../contracts/session';

const API_V1 = '/api/v1';

function requestOptions(
  context?: HttpContext,
  params?: HttpParams,
): { context?: HttpContext; params?: HttpParams } {
  return {
    ...(params ? { params } : {}),
    ...(context ? { context } : {}),
  };
}

/** Sole owner of API URL prefixes (TRD §7.3). */
@Injectable({ providedIn: 'root' })
export class ApiClient {
  private readonly http = inject(HttpClient);

  getSession(context?: HttpContext): Observable<SessionView> {
    return this.http.get<SessionView>(`${API_V1}/session`, requestOptions(context));
  }

  register(
    body: {
      displayName: string;
      email: string;
      password: string;
      passwordConfirmation: string;
    },
    context?: HttpContext,
  ): Observable<{ next: string }> {
    return this.http.post<{ next: string }>(
      `${API_V1}/auth/register`,
      body,
      requestOptions(context),
    );
  }

  login(
    body: { email: string; password: string },
    context?: HttpContext,
  ): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(`${API_V1}/auth/login`, body, requestOptions(context));
  }

  logout(context?: HttpContext): Observable<void> {
    return this.http.post<void>(`${API_V1}/auth/logout`, {}, requestOptions(context));
  }

  setPreferences(
    body: {
      language?: AppLanguage | null;
      theme?: ThemeChoice | null;
      next?: string | null;
    },
    context?: HttpContext,
  ): Observable<{ language: AppLanguage; theme: ThemeChoice; returnPath: string }> {
    return this.http.put<{ language: AppLanguage; theme: ThemeChoice; returnPath: string }>(
      `${API_V1}/preferences`,
      body,
      requestOptions(context),
    );
  }

  getCatalogue(context?: HttpContext): Observable<CatalogueView> {
    return this.http.get<CatalogueView>(`${API_V1}/catalogue`, requestOptions(context));
  }

  getPublicStatistics(context?: HttpContext): Observable<PublicStatisticsView> {
    return this.http.get<PublicStatisticsView>(
      `${API_V1}/public/statistics`,
      requestOptions(context),
    );
  }

  getPublicTracking(reference: string, context?: HttpContext): Observable<PublicTrackingView> {
    return this.http.get<PublicTrackingView>(
      `${API_V1}/public/tracking/${encodeURIComponent(reference)}`,
      requestOptions(context),
    );
  }

  getInsights(context?: HttpContext): Observable<InsightsView> {
    return this.http.get<InsightsView>(`${API_V1}/insights`, requestOptions(context));
  }

  exportComplaintsCsv(
    query?: {
      status?: string | null;
      q?: string | null;
      categoryId?: string | number | null;
    },
    context?: HttpContext,
  ): Observable<Blob> {
    const params = httpParams({
      status: query?.status,
      q: query?.q,
      categoryId: query?.categoryId,
    });
    return this.http.get(`${API_V1}/exports/complaints.csv`, {
      ...requestOptions(context, params),
      responseType: 'blob',
    });
  }

  getProfile(context?: HttpContext): Observable<ProfileView> {
    return this.http.get<ProfileView>(`${API_V1}/profile`, requestOptions(context));
  }

  updateProfile(body: UpdateProfileBody, context?: HttpContext): Observable<ProfileView> {
    return this.http.put<ProfileView>(`${API_V1}/profile`, body, requestOptions(context));
  }

  findSimilar(
    categoryId: number,
    lat: number,
    lon: number,
    context?: HttpContext,
  ): Observable<SimilarComplaintsView> {
    const params = httpParams({ categoryId, lat, lon });
    return this.http.get<SimilarComplaintsView>(
      `${API_V1}/complaints/similar`,
      requestOptions(context, params),
    );
  }

  submitComplaint(form: FormData, context?: HttpContext): Observable<SubmitComplaintResult> {
    return this.http.post<SubmitComplaintResult>(
      `${API_V1}/complaints`,
      form,
      requestOptions(context),
    );
  }

  listMyComplaints(
    query: {
      status?: string | null;
      q?: string | null;
      page?: number;
    },
    context?: HttpContext,
  ): Observable<MyComplaintsView> {
    const params = httpParams({ status: query.status, q: query.q, page: query.page });
    return this.http.get<MyComplaintsView>(
      `${API_V1}/me/complaints`,
      requestOptions(context, params),
    );
  }

  listMyDeletedComplaints(
    page = 0,
    context?: HttpContext,
  ): Observable<PageResult<DeletedComplaintListItem>> {
    const params = httpParams({ page });
    return this.http.get<PageResult<DeletedComplaintListItem>>(
      `${API_V1}/me/complaints/deleted`,
      requestOptions(context, params),
    );
  }

  getComplaintDetail(id: number, context?: HttpContext): Observable<ComplaintDetailView> {
    return this.http.get<ComplaintDetailView>(
      `${API_V1}/complaints/${id}`,
      requestOptions(context),
    );
  }

  confirmComplaint(id: number, context?: HttpContext): Observable<ComplaintActionResult> {
    return this.http.post<ComplaintActionResult>(
      `${API_V1}/complaints/${id}/confirm`,
      {},
      requestOptions(context),
    );
  }

  reopenComplaint(
    id: number,
    note: string,
    context?: HttpContext,
  ): Observable<ComplaintActionResult> {
    return this.http.post<ComplaintActionResult>(
      `${API_V1}/complaints/${id}/reopen`,
      { note },
      requestOptions(context),
    );
  }

  deleteComplaint(id: number, context?: HttpContext): Observable<ComplaintActionResult> {
    return this.http.post<ComplaintActionResult>(
      `${API_V1}/complaints/${id}/delete`,
      {},
      requestOptions(context),
    );
  }

  restoreComplaint(id: number, context?: HttpContext): Observable<ComplaintActionResult> {
    return this.http.post<ComplaintActionResult>(
      `${API_V1}/complaints/${id}/restore`,
      {},
      requestOptions(context),
    );
  }

  getAdminDashboard(context?: HttpContext): Observable<AdminDashboardView> {
    return this.http.get<AdminDashboardView>(`${API_V1}/admin/dashboard`, requestOptions(context));
  }

  assignComplaint(
    id: number,
    body: { departmentId: number; officerId: number; note: string },
    context?: HttpContext,
  ): Observable<ComplaintActionResult> {
    return this.http.post<ComplaintActionResult>(
      `${API_V1}/complaints/${id}/assign`,
      body,
      requestOptions(context),
    );
  }

  rejectComplaint(
    id: number,
    note: string,
    context?: HttpContext,
  ): Observable<ComplaintActionResult> {
    return this.http.post<ComplaintActionResult>(
      `${API_V1}/complaints/${id}/reject`,
      { note },
      requestOptions(context),
    );
  }

  startComplaint(
    id: number,
    note: string,
    context?: HttpContext,
  ): Observable<ComplaintActionResult> {
    return this.http.post<ComplaintActionResult>(
      `${API_V1}/complaints/${id}/start`,
      { note },
      requestOptions(context),
    );
  }

  progressComplaint(
    id: number,
    note: string,
    context?: HttpContext,
  ): Observable<ComplaintActionResult> {
    return this.http.post<ComplaintActionResult>(
      `${API_V1}/complaints/${id}/progress`,
      { note },
      requestOptions(context),
    );
  }

  resolveComplaint(
    id: number,
    form: FormData,
    context?: HttpContext,
  ): Observable<ComplaintActionResult> {
    return this.http.post<ComplaintActionResult>(
      `${API_V1}/complaints/${id}/resolve`,
      form,
      requestOptions(context),
    );
  }

  listOfficerComplaints(
    query: {
      status?: string | null;
      q?: string | null;
      page?: number;
    },
    context?: HttpContext,
  ): Observable<OfficerComplaintsPage> {
    const params = httpParams({ status: query.status, q: query.q, page: query.page });
    return this.http.get<OfficerComplaintsPage>(
      `${API_V1}/officer/complaints`,
      requestOptions(context, params),
    );
  }

  getOfficerDashboard(context?: HttpContext): Observable<OfficerDashboardView> {
    return this.http.get<OfficerDashboardView>(
      `${API_V1}/officer/dashboard`,
      requestOptions(context),
    );
  }

  listAdminComplaints(
    query: {
      status?: string | null;
      q?: string | null;
      categoryId?: number | null;
      page?: number;
    },
    context?: HttpContext,
  ): Observable<AdminComplaintsPage> {
    const params = httpParams({
      status: query.status,
      q: query.q,
      categoryId: query.categoryId || undefined,
      page: query.page,
    });
    return this.http.get<AdminComplaintsPage>(
      `${API_V1}/admin/complaints`,
      requestOptions(context, params),
    );
  }

  listOfficers(
    query?: {
      departmentId?: number | null;
      enabled?: boolean | null;
    },
    context?: HttpContext,
  ): Observable<OfficerListResult> {
    const params = httpParams({
      departmentId: query?.departmentId || undefined,
      enabled: query?.enabled,
    });
    return this.http.get<OfficerListResult>(
      `${API_V1}/admin/officers`,
      requestOptions(context, params),
    );
  }

  createOfficer(
    body: {
      displayName: string;
      email: string;
      password: string;
      departmentId: number;
    },
    context?: HttpContext,
  ): Observable<OfficerListItem> {
    return this.http.post<OfficerListItem>(
      `${API_V1}/admin/officers`,
      body,
      requestOptions(context),
    );
  }

  enableOfficer(id: number, context?: HttpContext): Observable<OfficerListItem> {
    return this.http.post<OfficerListItem>(
      `${API_V1}/admin/officers/${id}/enable`,
      {},
      requestOptions(context),
    );
  }

  disableOfficer(id: number, context?: HttpContext): Observable<OfficerListItem> {
    return this.http.post<OfficerListItem>(
      `${API_V1}/admin/officers/${id}/disable`,
      {},
      requestOptions(context),
    );
  }

  searchAddresses(q: string, context?: HttpContext): Observable<AddressSearchView> {
    const params = httpParams({ q });
    return this.http.get<AddressSearchView>(
      `${API_V1}/locations/search`,
      requestOptions(context, params),
    );
  }

  searchLocalities(q: string, context?: HttpContext): Observable<LocalitySearchView> {
    const params = httpParams({ q });
    return this.http.get<LocalitySearchView>(
      `${API_V1}/locations/localities`,
      requestOptions(context, params),
    );
  }

  reverseGeocode(lat: number, lon: number, context?: HttpContext): Observable<ReverseGeocodeView> {
    const params = httpParams({ lat, lon });
    return this.http.get<ReverseGeocodeView>(
      `${API_V1}/locations/reverse`,
      requestOptions(context, params),
    );
  }

  getZones(context?: HttpContext): Observable<ZonesView> {
    return this.http.get<ZonesView>(`${API_V1}/zones`, requestOptions(context));
  }

  getCommunityMap(
    query: {
      lat?: string | null;
      lon?: string | null;
      radiusKm?: string | null;
    },
    context?: HttpContext,
  ): Observable<CommunityListView> {
    return this.http.get<CommunityListView>(
      `${API_V1}/community/map`,
      requestOptions(
        context,
        httpParams({ lat: query.lat, lon: query.lon, radiusKm: query.radiusKm }),
      ),
    );
  }

  getNearbyFeed(
    query: {
      lat?: string | null;
      lon?: string | null;
      radiusKm?: string | null;
    },
    context?: HttpContext,
  ): Observable<CommunityListView> {
    return this.http.get<CommunityListView>(
      `${API_V1}/community/feed`,
      requestOptions(
        context,
        httpParams({ lat: query.lat, lon: query.lon, radiusKm: query.radiusKm }),
      ),
    );
  }

  getCommunityIssue(id: number, context?: HttpContext): Observable<CommunityIssueSummaryView> {
    return this.http.get<CommunityIssueSummaryView>(
      `${API_V1}/community/issues/${id}`,
      requestOptions(context),
    );
  }

  supportCommunityIssue(id: number, context?: HttpContext): Observable<CommunitySupportResult> {
    return this.http.post<CommunitySupportResult>(
      `${API_V1}/community/issues/${id}/support`,
      {},
      requestOptions(context),
    );
  }

  url(path: string): string {
    const suffix = path.startsWith('/') ? path : `/${path}`;
    return `${API_V1}${suffix}`;
  }
}
