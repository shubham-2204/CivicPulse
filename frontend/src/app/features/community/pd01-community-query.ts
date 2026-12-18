/**
 * PD-01 provisional URL query syntax for SCR-08 (AF-07 / IMP-032 still open).
 * Uses lat, lon and radiusKm, matching API-34/35. A zone or locality pick is
 * expressed as the resulting coordinates so no extra parameter is added.
 * Never treat as approved product behaviour until the owner confirms PD-01.
 */
export interface CommunityQuery {
  lat: string | null;
  lon: string | null;
  radiusKm: string | null;
  invalid: boolean;
}

export function parseCommunityQuery(params: { get(name: string): string | null }): CommunityQuery {
  const lat = emptyToNull(params.get('lat'));
  const lon = emptyToNull(params.get('lon'));
  const radiusKm = emptyToNull(params.get('radiusKm'));
  const latMissing = lat === null;
  const lonMissing = lon === null;
  if (latMissing !== lonMissing) {
    return { lat, lon, radiusKm, invalid: true };
  }
  if (!latMissing && (!isCoordinate(lat, -90, 90) || !isCoordinate(lon, -180, 180))) {
    return { lat, lon, radiusKm, invalid: true };
  }
  if (radiusKm !== null && !isRadius(radiusKm)) {
    return { lat, lon, radiusKm, invalid: true };
  }
  return { lat, lon, radiusKm, invalid: false };
}

export function communityQueryParams(query: {
  lat?: number | null;
  lon?: number | null;
  radiusKm?: number | null;
}): Record<string, string> {
  const params: Record<string, string> = {};
  if (query.lat != null && query.lon != null) {
    params['lat'] = String(query.lat);
    params['lon'] = String(query.lon);
  }
  if (query.radiusKm != null) {
    params['radiusKm'] = String(query.radiusKm);
  }
  return params;
}

export function isRadius(value: string | number): boolean {
  const n = typeof value === 'number' ? value : Number(value);
  return Number.isInteger(n) && n >= 1 && n <= 50;
}

function emptyToNull(value: string | null): string | null {
  if (value == null) {
    return null;
  }
  const trimmed = value.trim();
  return trimmed.length === 0 ? null : trimmed;
}

function isCoordinate(value: string | null, min: number, max: number): boolean {
  if (value == null) {
    return false;
  }
  const n = Number(value);
  return Number.isFinite(n) && n >= min && n <= max;
}
