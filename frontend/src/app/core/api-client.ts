import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import type { SessionView } from './contracts/session';

const API_V1 = '/api/v1';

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

  login(body: { email: string; password: string }): Observable<{ user: unknown }> {
    return this.http.post<{ user: unknown }>(`${API_V1}/auth/login`, body);
  }

  logout(): Observable<void> {
    return this.http.post<void>(`${API_V1}/auth/logout`, {});
  }

  setPreferences(body: {
    language?: string | null;
    theme?: string | null;
    next?: string | null;
  }): Observable<{ language: string; theme: string; returnPath: string }> {
    return this.http.put<{ language: string; theme: string; returnPath: string }>(
      `${API_V1}/preferences`,
      body,
    );
  }

  url(path: string): string {
    const suffix = path.startsWith('/') ? path : `/${path}`;
    return `${API_V1}${suffix}`;
  }
}
