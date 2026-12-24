/** Uppercase wire values shared with the API contracts. */

export type ComplaintStatus =
  | 'REPORTED'
  | 'ASSIGNED'
  | 'IN_PROGRESS'
  | 'RESOLVED'
  | 'CLOSED'
  | 'REJECTED';

export type ComplaintPriority = 'HIGH' | 'MEDIUM' | 'LOW';

export type EvidencePurpose = 'ORIGINAL' | 'REPAIR';

export type NoteKind = 'USER' | 'SYSTEM';

export type ReportedBy = 'YOU' | 'ANONYMOUS' | 'REGISTERED';

export type ComplaintAction =
  | 'assign'
  | 'reassign'
  | 'reject'
  | 'start'
  | 'progress'
  | 'resolve'
  | 'confirm'
  | 'reopen'
  | 'delete'
  | 'restore';

export type UserRole = 'CITIZEN' | 'OFFICER' | 'ADMINISTRATOR';

export type AppLanguage = 'en' | 'hi';

export type ThemeChoice = 'light' | 'dark' | 'system';
