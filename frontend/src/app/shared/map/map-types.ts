import type { ComplaintPriority, ComplaintStatus } from '../../core/contracts/domain';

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

export interface CivicMapMarker {
  id: number;
  lat: number;
  lon: number;
  title: string;
  priority: ComplaintPriority;
  status: ComplaintStatus;
  mine: boolean;
  accessibleName: string;
}
