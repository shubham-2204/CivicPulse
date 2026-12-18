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
