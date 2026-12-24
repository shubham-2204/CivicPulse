import type { AppLanguage, ThemeChoice, UserRole } from './domain';

export interface ProfileView {
  displayName: string;
  email: string;
  role: UserRole;
  memberSince: string;
  dateOfBirth: string | null;
  phone: string | null;
  address: string | null;
  city: string | null;
  postalCode: string | null;
  neighbourhood: string | null;
  homeLatitude: number | null;
  homeLongitude: number | null;
  language: AppLanguage;
  theme: ThemeChoice;
}

export interface UpdateProfileBody {
  displayName: string;
  dateOfBirth?: string | null;
  phone?: string | null;
  address?: string | null;
  city?: string | null;
  postalCode?: string | null;
  neighbourhood?: string | null;
  language: AppLanguage;
  theme: ThemeChoice;
  homeLatitude?: number | null;
  homeLongitude?: number | null;
}
