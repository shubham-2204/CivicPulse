import type { ComplaintStatus } from './domain';

export interface PublicStatisticsView {
  total: number;
  awaitingReview: number;
  beingWorkedOn: number;
  resolved: number;
  resolvedPercent: number;
  averageHoursToClosure: number | null;
  categoryCount: number;
  zoneCount: number;
}

export interface PublicNamedItem {
  name: string;
}

export interface PublicTimelineItem {
  eventCode: string;
  status: ComplaintStatus | null;
  at: string;
}

/** API-10 public tracking payload (BR-PUB-02). No description, photos, names or notes. */
export interface PublicTrackingView {
  reference: string;
  title: string;
  category: PublicNamedItem;
  department: PublicNamedItem;
  status: ComplaintStatus;
  zoneCode: string;
  address: string;
  createdAt: string;
  dueAt: string;
  overdue: boolean;
  updatedAt: string;
  timeline: PublicTimelineItem[];
}
