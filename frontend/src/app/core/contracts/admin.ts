import type { ComplaintListItem, PageResult } from './complaints';

export interface OfficerDepartmentRef {
  id: number;
  name: string;
}

export interface OfficerListItem {
  id: number;
  displayName: string;
  email: string;
  department: OfficerDepartmentRef;
  enabled: boolean;
  createdAt: string;
}

export interface OfficerListResult {
  items: OfficerListItem[];
}

export type AdminComplaintsPage = PageResult<ComplaintListItem>;

export interface AdminDashboardTiles {
  all: number;
  awaitingReview: number;
  assignedOrInProgress: number;
  overdue: number;
  verifiedClosed: number;
  averageHoursToClosure: number | null;
  activeOfficers: number;
}

export interface DepartmentWorkloadItem {
  department: { id: number; code: string; name: string };
  open: number;
  overdue: number;
  closed: number;
}

export interface ZoneCountItem {
  zoneCode: string;
  count: number;
}

export interface TopServiceItem {
  category: { id: number; code: string; name: string };
  count: number;
}

export interface AdminDashboardView {
  tiles: AdminDashboardTiles;
  awaitingReview: ComplaintListItem[];
  departmentWorkload: DepartmentWorkloadItem[];
  overdue: ComplaintListItem[];
  overdueTotal: number;
  byZone: ZoneCountItem[];
  topServices: TopServiceItem[];
}
