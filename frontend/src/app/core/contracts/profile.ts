export interface ProfileView {
  displayName: string;
  email: string;
  role: string;
  memberSince: string;
  dateOfBirth: string | null;
  phone: string | null;
  address: string | null;
  city: string | null;
  postalCode: string | null;
  neighbourhood: string | null;
  homeLatitude: number | null;
  homeLongitude: number | null;
  language: string;
  theme: string;
}

export interface UpdateProfileBody {
  displayName: string;
  dateOfBirth?: string | null;
  phone?: string | null;
  address?: string | null;
  city?: string | null;
  postalCode?: string | null;
  neighbourhood?: string | null;
  language: string;
  theme: string;
  homeLatitude?: number | null;
  homeLongitude?: number | null;
}
