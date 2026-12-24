import type {
  ComplaintAction,
  ComplaintPriority,
  ComplaintStatus,
  EvidencePurpose,
  NoteKind,
  ReportedBy,
} from './domain';

export interface SimilarComplaintItem {
  id: number;
  reference: string;
  title: string;
  address: string;
  status: ComplaintStatus;
  distanceMeters: number;
  supporterCount: number;
  priority: ComplaintPriority;
  canLink: boolean;
}

export interface SimilarComplaintsView {
  items: SimilarComplaintItem[];
}

export interface SubmitComplaintResult {
  id: number;
  reference: string;
  status: ComplaintStatus;
  department: { id: number; name: string };
  dueAt: string;
}

/** Router state payload for the one-time acknowledgement banner (IMP-125). */
export interface SubmissionAcknowledgement {
  reference: string;
  departmentName: string;
  dueAt: string;
  complaintId: number;
}

export interface CategoryRef {
  id: number;
  code: string;
  name: string;
}

export interface DepartmentRef {
  id: number;
  code: string;
  name: string;
}

export interface ComplaintListItem {
  id: number;
  reference: string;
  title: string;
  address: string;
  status: ComplaintStatus;
  overdue: boolean;
  dueAt: string;
  createdAt: string;
  updatedAt: string;
  category: CategoryRef;
  department: DepartmentRef;
  zoneCode: string;
  anonymous: boolean;
  assignedOfficerName: string | null;
}

export interface PageResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalItems: number;
  totalPages: number;
}

export interface StatusCounts {
  REPORTED: number;
  ASSIGNED: number;
  IN_PROGRESS: number;
  RESOLVED: number;
  CLOSED: number;
  REJECTED: number;
}

export interface MyComplaintsView {
  page: PageResult<ComplaintListItem>;
  counts: StatusCounts;
}

export interface DeletedComplaintListItem {
  id: number;
  reference: string;
  title: string;
  address: string;
  deletedAt: string;
}

export interface EvidenceItem {
  id: number;
  purpose: EvidencePurpose;
  contentType: string;
  width: number;
  height: number;
  createdAt: string;
  url: string;
}

export interface TimelineEventItem {
  id: number;
  eventCode: string;
  toStatus: ComplaintStatus;
  note: string | null;
  noteKind: NoteKind;
  subjectName: string | null;
  actorName: string;
  actorIsAnonymous: boolean;
  createdAt: string;
}

export interface ComplaintDetailView {
  id: number;
  reference: string;
  title: string;
  address: string;
  status: ComplaintStatus;
  overdue: boolean;
  dueAt: string;
  createdAt: string;
  updatedAt: string;
  category: CategoryRef;
  department: DepartmentRef;
  zoneCode: string;
  anonymous: boolean;
  assignedOfficerName: string | null;
  description: string;
  latitude: number;
  longitude: number;
  reportedBy: ReportedBy;
  resolvedAt: string | null;
  closedAt: string | null;
  evidence: EvidenceItem[];
  timeline: TimelineEventItem[];
  actions: ComplaintAction[];
}

export interface ComplaintActionResult {
  id: number;
  status: ComplaintStatus;
  updatedAt: string;
  deleted?: boolean | null;
}
