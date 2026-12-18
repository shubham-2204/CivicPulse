import type { CategoryRef } from './complaints';
import type { DepartmentWorkloadItem, ZoneCountItem } from './admin';

export interface InsightsStatusCounts {
  REPORTED: number;
  ASSIGNED: number;
  IN_PROGRESS: number;
  RESOLVED: number;
  CLOSED: number;
  REJECTED: number;
}

export interface InsightsCategoryCount {
  category: CategoryRef;
  count: number;
}

export type InsightsScope = 'OWN' | 'ASSIGNED' | 'ALL';

export interface InsightsView {
  scope: InsightsScope;
  statusCounts: InsightsStatusCounts;
  overdueCount: number;
  zonesWithComplaints: number;
  averageHoursToClosure: number | null;
  byCategory: InsightsCategoryCount[];
  byZone: ZoneCountItem[];
  departmentWorkload?: DepartmentWorkloadItem[] | null;
}
