import type { CategoryRef } from './complaints';
import type { ComplaintPriority, ComplaintStatus } from './domain';

export type CommunityAreaSource = 'REQUEST' | 'HOME' | 'CITY';

export interface CommunityAreaView {
  lat: number | null;
  lon: number | null;
  radiusKm: number;
  source: CommunityAreaSource;
}

export interface CommunityCardView {
  complaintId: number;
  reference: string;
  title: string;
  category: CategoryRef;
  address: string;
  zoneCode: string;
  status: ComplaintStatus;
  progressPercent: number;
  reporterCount: number;
  supporterCount: number;
  priority: ComplaintPriority;
  distanceMeters: number | null;
  latitude: number;
  longitude: number;
  mine: boolean;
  supportedByMe: boolean;
}

export interface CommunityListView {
  area: CommunityAreaView;
  items: CommunityCardView[];
}

export interface PublicTimelineItemView {
  eventCode: string;
  status: ComplaintStatus | null;
  at: string;
}

export interface CommunityIssueSummaryView extends CommunityCardView {
  createdAt: string;
  publicTimeline: PublicTimelineItemView[];
  canOpenFullReport: boolean;
  canSupport: boolean;
}

export interface CommunitySupportResult {
  supported: boolean;
  supporterCount: number;
}
