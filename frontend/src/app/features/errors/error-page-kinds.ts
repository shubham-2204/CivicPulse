import type { CpIconName } from '../../shared/icons/icon-registry';

/** Interceptor kind slugs (PD-02 renames deferred — AF-07 / IMP-032). */
export type ErrorPageKind =
  | 'wrong-role'
  | 'report-not-available'
  | 'request-not-verified'
  | 'page-not-found'
  | 'report-missing'
  | 'status-conflict'
  | 'invalid-input'
  | 'upload-too-large'
  | 'service-unavailable'
  | 'other-failure';

export interface ErrorPageSpec {
  titleKey: string;
  detailKey: string;
  icon: CpIconName;
  tone: 'info' | 'warning' | 'error';
  action: 'home' | 'reload' | null;
}

export const ERROR_PAGE_KINDS: ErrorPageKind[] = [
  'wrong-role',
  'report-not-available',
  'request-not-verified',
  'page-not-found',
  'report-missing',
  'status-conflict',
  'invalid-input',
  'upload-too-large',
  'service-unavailable',
  'other-failure',
];

export function errorPageSpec(kind: string): ErrorPageSpec {
  switch (kind as ErrorPageKind) {
    case 'wrong-role':
      return {
        titleKey: 'errors.page.wrongRoleTitle',
        detailKey: 'errors.ROLE_NOT_ALLOWED',
        icon: 'lock',
        tone: 'info',
        action: null,
      };
    case 'report-not-available':
      return {
        titleKey: 'errors.page.actionFailedTitle',
        detailKey: 'errors.REPORT_NOT_AVAILABLE',
        icon: 'lock',
        tone: 'info',
        action: null,
      };
    case 'request-not-verified':
      return {
        titleKey: 'errors.page.actionFailedTitle',
        detailKey: 'errors.CSRF_INVALID',
        icon: 'warning',
        tone: 'warning',
        action: null,
      };
    case 'page-not-found':
      return {
        titleKey: 'errors.page.notFoundTitle',
        detailKey: 'errors.PAGE_NOT_FOUND',
        icon: 'info',
        tone: 'info',
        action: 'home',
      };
    case 'report-missing':
      return {
        titleKey: 'errors.page.actionFailedTitle',
        detailKey: 'errors.REPORT_NOT_FOUND',
        icon: 'info',
        tone: 'info',
        action: null,
      };
    case 'status-conflict':
      return {
        titleKey: 'errors.page.conflictTitle',
        detailKey: 'errors.STATUS_CONFLICT',
        icon: 'reload',
        tone: 'warning',
        action: 'reload',
      };
    case 'invalid-input':
      return {
        titleKey: 'errors.page.actionFailedTitle',
        detailKey: 'errors.VALIDATION_FAILED',
        icon: 'warning',
        tone: 'warning',
        action: null,
      };
    case 'upload-too-large':
      return {
        titleKey: 'errors.page.actionFailedTitle',
        detailKey: 'errors.PAYLOAD_TOO_LARGE',
        icon: 'warning',
        tone: 'warning',
        action: null,
      };
    case 'service-unavailable':
      return {
        titleKey: 'errors.page.unavailableTitle',
        detailKey: 'errors.SERVICE_UNAVAILABLE',
        icon: 'error',
        tone: 'error',
        action: null,
      };
    case 'other-failure':
    default:
      return {
        titleKey: 'errors.page.unexpectedTitle',
        detailKey: 'errors.INTERNAL_ERROR',
        icon: 'error',
        tone: 'error',
        action: null,
      };
  }
}
