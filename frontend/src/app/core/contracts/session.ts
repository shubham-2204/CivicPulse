import type { AppLanguage, ThemeChoice, UserRole } from './domain';

export interface SessionView {
  authenticated: boolean;
  sessionExpired: boolean;
  user: SessionUserView | null;
  preferences: SessionPreferencesView;
  city: SessionCityView;
  maps: SessionMapsView;
  limits: SessionLimitsView;
  demo: SessionDemoView | null;
}

export interface SessionUserView {
  displayName: string;
  role: UserRole;
  landingPath: string;
}

export interface LoginResponse {
  user: SessionUserView;
}

export interface SessionPreferencesView {
  language: AppLanguage;
  theme: ThemeChoice;
}

export interface SessionCityView {
  name: string;
  centre: { lat: number; lon: number };
  defaultRadiusKm: number;
}

export interface SessionMapsView {
  street: SessionMapLayerView;
  satellite: SessionMapLayerView;
}

export interface SessionMapLayerView {
  urlTemplate: string;
  attribution: string;
  maxZoom: number;
}

export interface SessionLimitsView {
  titleMinLength: number;
  titleMaxLength: number;
  descriptionMinLength: number;
  descriptionMaxLength: number;
  addressMinLength: number;
  addressMaxLength: number;
  noteMinLength: number;
  noteMaxLength: number;
  pageSize: number;
  pageMax: number;
  csvMaxRows: number;
  communityWindow: number;
  communityIssuesMax: number;
  openWorkMax: number;
  photoMaxBytes: number;
  photoMaxSidePixels: number;
  photoMaxTotalPixels: number;
  radiusKmMin: number;
  radiusKmMax: number;
  radiusKmDefault: number;
  duplicateSuggestionRadiusMeters: number;
  duplicateLinkRadiusMeters: number;
  sessionMinutes: number;
  passwordMinLength: number;
  passwordMaxLength: number;
  passwordMaxUtf8Bytes: number;
  zoneRadiusMeters: number;
  reverseFallbackRadiusMeters: number;
  earthRadiusMeters: number;
}

export interface SessionDemoView {
  password: string;
  accounts: { role: UserRole; email: string }[];
}
