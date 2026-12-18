import type { ComplaintListItem, PageResult } from './complaints';

export type OfficerComplaintsPage = PageResult<ComplaintListItem>;

export interface OfficerDashboardTiles {
  newAssignments: number;
  inProgress: number;
  awaitingCitizenCheck: number;
  overdue: number;
  verifiedClosed: number;
  averageHoursToClosure: number | null;
}

export interface OfficerDashboardView {
  tiles: OfficerDashboardTiles;
  needsAttention: ComplaintListItem[];
  latest: ComplaintListItem[];
}
