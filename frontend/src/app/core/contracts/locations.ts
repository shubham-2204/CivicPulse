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
