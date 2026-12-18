import type { CategoryRef } from './complaints';

export type CommunityAreaSource = 'REQUEST' | 'HOME' | 'CITY';

export interface CommunityAreaView {
  latitude: number | null;
  longitude: number | null;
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
  status: string;
  progressPercent: number;
  reporterCount: number;
  supporterCount: number;
  priority: string;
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
  status: string | null;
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
