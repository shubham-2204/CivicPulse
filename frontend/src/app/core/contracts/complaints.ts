export interface SimilarComplaintItem {
  id: number;
  reference: string;
  title: string;
  address: string;
  status: string;
  distanceMeters: number;
  supporterCount: number;
  priority: string;
  canLink: boolean;
}

export interface SimilarComplaintsView {
  items: SimilarComplaintItem[];
}

export interface SubmitComplaintResult {
  id: number;
  reference: string;
  status: string;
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
