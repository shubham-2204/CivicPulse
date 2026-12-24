import { Injectable } from '@angular/core';

const STORAGE_KEY = 'cp_area';

export interface CommunityArea {
  lat: number;
  lon: number;
}

/** Post-registration community area (TA-17) — sessionStorage only. */
@Injectable({ providedIn: 'root' })
export class CommunityAreaStore {
  setArea(lat: number, lon: number): void {
    const payload: CommunityArea = { lat, lon };
    sessionStorage.setItem(STORAGE_KEY, JSON.stringify(payload));
  }

  getArea(): CommunityArea | null {
    try {
      const raw = sessionStorage.getItem(STORAGE_KEY);
      if (!raw) {
        return null;
      }
      const parsed = JSON.parse(raw) as CommunityArea;
      if (typeof parsed.lat === 'number' && typeof parsed.lon === 'number') {
        return parsed;
      }
      return null;
    } catch {
      return null;
    }
  }

  clear(): void {
    sessionStorage.removeItem(STORAGE_KEY);
  }
}
