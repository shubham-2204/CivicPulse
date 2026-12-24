import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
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

function communityParams(query: {
  lat?: string | null;
  lon?: string | null;
  radiusKm?: string | null;
}): HttpParams {
  let params = new HttpParams();
  if (query.lat) {
    params = params.set('lat', query.lat);
  }
  if (query.lon) {
    params = params.set('lon', query.lon);
  }
  if (query.radiusKm) {
    params = params.set('radiusKm', query.radiusKm);
  }
  return params;
}

/** Sole owner of API URL prefixes (TRD §7.3). */
@Injectable({ providedIn: 'root' })
export class ApiClient {
  private readonly http = inject(HttpClient);

  getSession(): Observable<SessionView> {
    return this.http.get<SessionView>(`${API_V1}/session`);
  }

  register(body: {
    displayName: string;
    email: string;
    password: string;
    passwordConfirmation: string;
  }): Observable<{ next: string }> {
    return this.http.post<{ next: string }>(`${API_V1}/auth/register`, body);
  }

  login(body: { email: string; password: string }): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(`${API_V1}/auth/login`, body);
  }

  logout(): Observable<void> {
    return this.http.post<void>(`${API_V1}/auth/logout`, {});
  }

  setPreferences(body: {
    language?: AppLanguage | null;
    theme?: ThemeChoice | null;
    next?: string | null;
  }): Observable<{ language: AppLanguage; theme: ThemeChoice; returnPath: string }> {
    return this.http.put<{ language: AppLanguage; theme: ThemeChoice; returnPath: string }>(
      `${API_V1}/preferences`,
      body,
    );
  }

  getCatalogue(): Observable<CatalogueView> {
    return this.http.get<CatalogueView>(`${API_V1}/catalogue`);
  }

  getPublicStatistics(): Observable<PublicStatisticsView> {
    return this.http.get<PublicStatisticsView>(`${API_V1}/public/statistics`);
  }

  getPublicTracking(reference: string): Observable<PublicTrackingView> {
    return this.http.get<PublicTrackingView>(
      `${API_V1}/public/tracking/${encodeURIComponent(reference)}`,
    );
  }

  getInsights(): Observable<InsightsView> {
    return this.http.get<InsightsView>(`${API_V1}/insights`);
  }

  exportComplaintsCsv(query?: {
    status?: string | null;
    q?: string | null;
    categoryId?: string | number | null;
  }): Observable<Blob> {
    let params = new HttpParams();
    if (query?.status) {
      params = params.set('status', query.status);
    }
    if (query?.q) {
      params = params.set('q', query.q);
    }
    if (query?.categoryId !== undefined && query.categoryId !== null && query.categoryId !== '') {
      params = params.set('categoryId', String(query.categoryId));
    }
    return this.http.get(`${API_V1}/exports/complaints.csv`, { params, responseType: 'blob' });
  }

  getProfile(): Observable<ProfileView> {
    return this.http.get<ProfileView>(`${API_V1}/profile`);
  }

  updateProfile(body: UpdateProfileBody): Observable<ProfileView> {
    return this.http.put<ProfileView>(`${API_V1}/profile`, body);
  }

  findSimilar(categoryId: number, lat: number, lon: number): Observable<SimilarComplaintsView> {
    const params = new HttpParams()
      .set('categoryId', String(categoryId))
      .set('lat', String(lat))
      .set('lon', String(lon));
    return this.http.get<SimilarComplaintsView>(`${API_V1}/complaints/similar`, { params });
  }

  submitComplaint(form: FormData): Observable<SubmitComplaintResult> {
    return this.http.post<SubmitComplaintResult>(`${API_V1}/complaints`, form);
  }

  listMyComplaints(query: {
    status?: string | null;
    q?: string | null;
    page?: number;
  }): Observable<MyComplaintsView> {
    let params = new HttpParams();
    if (query.status) {
      params = params.set('status', query.status);
    }
    if (query.q) {
      params = params.set('q', query.q);
    }
    if (query.page !== undefined && query.page !== null) {
      params = params.set('page', String(query.page));
    }
    return this.http.get<MyComplaintsView>(`${API_V1}/me/complaints`, { params });
  }

  listMyDeletedComplaints(page = 0): Observable<PageResult<DeletedComplaintListItem>> {
    const params = new HttpParams().set('page', String(page));
    return this.http.get<PageResult<DeletedComplaintListItem>>(`${API_V1}/me/complaints/deleted`, {
      params,
    });
  }

  getComplaintDetail(id: number): Observable<ComplaintDetailView> {
    return this.http.get<ComplaintDetailView>(`${API_V1}/complaints/${id}`);
  }

  confirmComplaint(id: number): Observable<ComplaintActionResult> {
    return this.http.post<ComplaintActionResult>(`${API_V1}/complaints/${id}/confirm`, {});
  }

  reopenComplaint(id: number, note: string): Observable<ComplaintActionResult> {
    return this.http.post<ComplaintActionResult>(`${API_V1}/complaints/${id}/reopen`, {
      note,
    });
  }

  deleteComplaint(id: number): Observable<ComplaintActionResult> {
    return this.http.post<ComplaintActionResult>(`${API_V1}/complaints/${id}/delete`, {});
  }

  restoreComplaint(id: number): Observable<ComplaintActionResult> {
    return this.http.post<ComplaintActionResult>(`${API_V1}/complaints/${id}/restore`, {});
  }

  getAdminDashboard(): Observable<AdminDashboardView> {
    return this.http.get<AdminDashboardView>(`${API_V1}/admin/dashboard`);
  }

  assignComplaint(
    id: number,
    body: { departmentId: number; officerId: number; note: string },
  ): Observable<ComplaintActionResult> {
    return this.http.post<ComplaintActionResult>(`${API_V1}/complaints/${id}/assign`, body);
  }

  rejectComplaint(id: number, note: string): Observable<ComplaintActionResult> {
    return this.http.post<ComplaintActionResult>(`${API_V1}/complaints/${id}/reject`, { note });
  }

  startComplaint(id: number, note: string): Observable<ComplaintActionResult> {
    return this.http.post<ComplaintActionResult>(`${API_V1}/complaints/${id}/start`, { note });
  }

  progressComplaint(id: number, note: string): Observable<ComplaintActionResult> {
    return this.http.post<ComplaintActionResult>(`${API_V1}/complaints/${id}/progress`, { note });
  }

  resolveComplaint(id: number, form: FormData): Observable<ComplaintActionResult> {
    return this.http.post<ComplaintActionResult>(`${API_V1}/complaints/${id}/resolve`, form);
  }

  listOfficerComplaints(query: {
    status?: string | null;
    q?: string | null;
    page?: number;
  }): Observable<OfficerComplaintsPage> {
    let params = new HttpParams();
    if (query.status) {
      params = params.set('status', query.status);
    }
    if (query.q) {
      params = params.set('q', query.q);
    }
    if (query.page !== undefined && query.page !== null) {
      params = params.set('page', String(query.page));
    }
    return this.http.get<OfficerComplaintsPage>(`${API_V1}/officer/complaints`, { params });
  }

  getOfficerDashboard(): Observable<OfficerDashboardView> {
    return this.http.get<OfficerDashboardView>(`${API_V1}/officer/dashboard`);
  }

  listAdminComplaints(query: {
    status?: string | null;
    q?: string | null;
    categoryId?: number | null;
    page?: number;
  }): Observable<AdminComplaintsPage> {
    let params = new HttpParams();
    if (query.status) {
      params = params.set('status', query.status);
    }
    if (query.q) {
      params = params.set('q', query.q);
    }
    if (query.categoryId) {
      params = params.set('categoryId', String(query.categoryId));
    }
    if (query.page !== undefined && query.page !== null) {
      params = params.set('page', String(query.page));
    }
    return this.http.get<AdminComplaintsPage>(`${API_V1}/admin/complaints`, { params });
  }

  listOfficers(query?: {
    departmentId?: number | null;
    enabled?: boolean | null;
  }): Observable<OfficerListResult> {
    let params = new HttpParams();
    if (query?.departmentId) {
      params = params.set('departmentId', String(query.departmentId));
    }
    if (query?.enabled !== undefined && query?.enabled !== null) {
      params = params.set('enabled', String(query.enabled));
    }
    return this.http.get<OfficerListResult>(`${API_V1}/admin/officers`, { params });
  }

  createOfficer(body: {
    displayName: string;
    email: string;
    password: string;
    departmentId: number;
  }): Observable<OfficerListItem> {
    return this.http.post<OfficerListItem>(`${API_V1}/admin/officers`, body);
  }

  enableOfficer(id: number): Observable<OfficerListItem> {
    return this.http.post<OfficerListItem>(`${API_V1}/admin/officers/${id}/enable`, {});
  }

  disableOfficer(id: number): Observable<OfficerListItem> {
    return this.http.post<OfficerListItem>(`${API_V1}/admin/officers/${id}/disable`, {});
  }

  searchAddresses(q: string): Observable<AddressSearchView> {
    const params = new HttpParams().set('q', q);
    return this.http.get<AddressSearchView>(`${API_V1}/locations/search`, { params });
  }

  searchLocalities(q: string): Observable<LocalitySearchView> {
    const params = new HttpParams().set('q', q);
    return this.http.get<LocalitySearchView>(`${API_V1}/locations/localities`, { params });
  }

  reverseGeocode(lat: number, lon: number): Observable<ReverseGeocodeView> {
    const params = new HttpParams().set('lat', String(lat)).set('lon', String(lon));
    return this.http.get<ReverseGeocodeView>(`${API_V1}/locations/reverse`, { params });
  }

  getZones(): Observable<ZonesView> {
    return this.http.get<ZonesView>(`${API_V1}/zones`);
  }

  getCommunityMap(query: {
    lat?: string | null;
    lon?: string | null;
    radiusKm?: string | null;
  }): Observable<CommunityListView> {
    return this.http.get<CommunityListView>(`${API_V1}/community/map`, {
      params: communityParams(query),
    });
  }

  getNearbyFeed(query: {
    lat?: string | null;
    lon?: string | null;
    radiusKm?: string | null;
  }): Observable<CommunityListView> {
    return this.http.get<CommunityListView>(`${API_V1}/community/feed`, {
      params: communityParams(query),
    });
  }

  getCommunityIssue(id: number): Observable<CommunityIssueSummaryView> {
    return this.http.get<CommunityIssueSummaryView>(`${API_V1}/community/issues/${id}`);
  }

  supportCommunityIssue(id: number): Observable<CommunitySupportResult> {
    return this.http.post<CommunitySupportResult>(`${API_V1}/community/issues/${id}/support`, {});
  }

  url(path: string): string {
    const suffix = path.startsWith('/') ? path : `/${path}`;
    return `${API_V1}${suffix}`;
  }
}
