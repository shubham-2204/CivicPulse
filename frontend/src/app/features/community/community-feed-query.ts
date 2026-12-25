/**
 * URL query syntax for the community feed.
 * Uses lat, lon and radiusKm. A zone or locality pick is expressed as the
 * resulting coordinates so no extra parameter is added.
 */
export interface CommunityFeedQuery {
  lat: string | null;
  lon: string | null;
  radiusKm: string | null;
  invalid: boolean;
}

export function parseCommunityFeedQuery(params: {
  get(name: string): string | null;
}): CommunityFeedQuery {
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
  if (radiusKm !== null && !isCommunityRadius(radiusKm)) {
    return { lat, lon, radiusKm, invalid: true };
  }
  return { lat, lon, radiusKm, invalid: false };
}

export function communityFeedQueryParams(query: {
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

export function isCommunityRadius(value: string | number): boolean {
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
