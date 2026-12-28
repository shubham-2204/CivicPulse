export interface ZoneCentreView {
  lat: number;
  lon: number;
}

export interface ZoneItemView {
  code: string;
  nameEn: string;
  nameHi: string;
  centre: ZoneCentreView;
  localityCount: number;
}

export interface OtherZoneView {
  code: string;
  nameEn: string;
  nameHi: string;
}

export interface ZonesView {
  zones: ZoneItemView[];
  other: OtherZoneView;
}

export interface AddressSearchItem {
  label: string;
  lat: number;
  lon: number;
  source: string;
}

export interface AddressSearchView {
  items: AddressSearchItem[];
  externalAvailable: boolean;
}

export interface LocalitySearchItem {
  code: string;
  nameEn: string;
  nameHi: string;
  zoneCode: string;
  labelEn: string;
  labelHi: string;
  lat: number;
  lon: number;
}

export interface LocalitySearchView {
  items: LocalitySearchItem[];
}

export interface NearestLocalityView {
  code: string;
  labelEn: string;
  labelHi: string;
}

export interface ReverseGeocodeView {
  source: string;
  address: string | null;
  nearestLocality: NearestLocalityView | null;
  lat: number;
  lon: number;
}
