export interface MapCoordinates {
  lat: number;
  lon: number;
}

export interface MapLayerConfig {
  urlTemplate: string;
  attribution: string;
  maxZoom: number;
}

export interface CivicMapConfig {
  street: MapLayerConfig;
  satellite: MapLayerConfig;
  centre: MapCoordinates;
  zoom?: number;
}
