import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const root = path.join(__dirname, '..');

const errorsEn = {
  AUTH_REQUIRED: 'Your session has expired. Please sign in again.',
  INVALID_CREDENTIALS: 'Email or password is incorrect.',
  ROLE_NOT_ALLOWED: 'Use the workspace assigned to your account.',
  REPORT_NOT_AVAILABLE: 'This report is not available to your account.',
  CSRF_INVALID: 'We could not verify this request. Reload the page and try again.',
  REPORT_NOT_FOUND: 'This report could not be found.',
  TRACKING_NOT_FOUND: 'No complaint found with this reference number.',
  PAGE_NOT_FOUND: 'Check the address or return to the home page.',
  STATUS_CONFLICT:
    "This action is not available for the report's current status. Reload the report to see the latest update.",
  ASSIGN_STATUS_CONFLICT: 'Only reported or assigned issues can be assigned or reassigned.',
  REJECT_STATUS_CONFLICT: 'Only a report awaiting review can be rejected.',
  REPAIR_EVIDENCE_REQUIRED: 'Repair evidence is required before confirmation.',
  OFFICER_HAS_ACTIVE_WORK:
    'This officer has active reports. Complete or reassign their work before disabling the account.',
  SUPPORT_INACTIVE: 'Only active issues can receive support.',
  VALIDATION_FAILED: 'Check the highlighted fields.',
  REPORT_DETAILS_INVALID: 'Check the report details and location.',
  CATEGORY_INVALID: 'Choose a valid category.',
  LINK_INVALID: 'Choose an active report of the same issue within 150 metres.',
  PHOTO_MISSING: 'Add a PNG or JPEG photograph.',
  PHOTO_TOO_LARGE: 'Choose an image smaller than 5 MB.',
  PHOTO_NOT_AN_IMAGE: 'Choose a valid PNG or JPEG image.',
  PHOTO_FORMAT_UNSUPPORTED: 'Only PNG and JPEG images are accepted.',
  PHOTO_DIMENSIONS_EXCEEDED: 'Use an image up to 5,000 pixels per side and 12 megapixels.',
  PHOTO_UNREADABLE: 'We could not read this image. Choose a PNG or JPEG.',
  NOTE_REQUIRED_REASON: 'Add a reason or update between 5 and 1,000 characters.',
  NOTE_REQUIRED_UPDATE: 'Add an update between 5 and 1,000 characters.',
  DEPARTMENT_INVALID: 'Choose an enabled department.',
  OFFICER_INVALID: 'Choose an enabled officer from the selected department.',
  OFFICER_UNKNOWN: 'Choose a valid officer.',
  SUPPORT_OWN: 'You are already the reporter of this issue.',
  PAGE_INVALID: 'Choose a valid page.',
  STATUS_FILTER_INVALID: 'Choose a valid status filter.',
  AREA_INVALID: 'Choose a valid location and area.',
  MALFORMED_REQUEST: 'The request could not be understood.',
  EDIT_NOT_ALLOWED: 'Submitted reports cannot be edited. Delete the report and submit a new one.',
  PAYLOAD_TOO_LARGE: 'Choose an image smaller than 5 MB.',
  SERVICE_UNAVAILABLE: 'We could not save or load your information. Please try again shortly.',
  INTERNAL_ERROR: 'Please try again in a moment.',
  REQUIRED: 'This field is required.',
  TOO_SHORT: 'Enter at least the minimum number of characters.',
  TOO_LONG: 'Enter no more than the maximum number of characters.',
  INVALID_EMAIL: 'Enter a valid email address.',
  PASSWORD_RULE: 'Use at least 10 characters and no more than 72 UTF-8 bytes for your password.',
  PASSWORDS_DO_NOT_MATCH: 'Passwords do not match.',
  EMAIL_ALREADY_REGISTERED: 'An account with this email already exists.',
  INVALID_PHONE: 'Enter a valid phone number.',
  INVALID_POSTAL_CODE: 'Enter a valid postal code.',
  DATE_NOT_IN_PAST: 'Choose a date in the past.',
  INVALID_LANGUAGE: 'Choose a valid language.',
  INVALID_THEME: 'Choose a valid theme.',
  INVALID_COORDINATE: 'Choose a valid location on the map.',
  HOME_LOCATION_PAIR: 'Provide both home coordinates together.',
};

/** Provisional Hindi (DO-05): functional parity, not approved wording. */
const errorsHi = Object.fromEntries(
  Object.entries(errorsEn).map(([k, v]) => [k, `[hi] ${v}`]),
);

const departments = {
  ROADS: 'Roads',
  STREET_LIGHTING: 'Street lighting',
  SANITATION: 'Sanitation',
  WATER_SERVICES: 'Water services',
  SEWERAGE_DRAINAGE: 'Sewerage and drainage',
  ANIMAL_CONTROL: 'Animal control',
  ENFORCEMENT_VIGILANCE: 'Enforcement and vigilance',
  HORTICULTURE: 'Horticulture',
  PUBLIC_HEALTH: 'Public health',
};

const categories = {
  ROADS: 'Roads',
  STREETLIGHTS: 'Streetlights',
  GARBAGE: 'Garbage',
  WATER_SUPPLY: 'Water supply',
  DRAINAGE: 'Drainage',
  SEWER_OVERFLOW: 'Sewer overflow',
  WATERLOGGING: 'Waterlogging',
  STRAY_ANIMALS: 'Stray animals',
  DEAD_ANIMAL_REMOVAL: 'Dead animal removal',
  ENCROACHMENT: 'Encroachment',
  ILLEGAL_HOARDINGS: 'Illegal hoardings',
  PARKS_AND_GARDENS: 'Parks and gardens',
  FALLEN_TREES: 'Fallen trees',
  PUBLIC_TOILETS: 'Public toilets',
  MOSQUITO_CONTROL: 'Mosquito control',
  DAMAGED_FOOTPATHS: 'Damaged footpaths',
};

const timeline = {
  REPORTED: 'Reported',
  ASSIGNED: 'Assigned',
  REASSIGNED: 'Reassigned',
  REJECTED: 'Rejected',
  WORK_STARTED: 'Work started',
  PROGRESS_UPDATE: 'Progress update',
  REPAIR_SUBMITTED: 'Repair submitted',
  CITIZEN_CONFIRMED: 'Citizen confirmed',
  REOPENED: 'Reopened',
  DELETED: 'Deleted',
  RESTORED: 'Restored',
};

const status = {
  REPORTED: 'Reported',
  ASSIGNED: 'Assigned',
  IN_PROGRESS: 'In progress',
  RESOLVED: 'Resolved',
  CLOSED: 'Closed',
  REJECTED: 'Rejected',
  OVERDUE: 'Overdue',
};

const priority = {
  HIGH: 'High',
  MEDIUM: 'Medium',
  LOW: 'Low',
  CLOSED: 'Closed',
};

const role = {
  CITIZEN: 'Citizen',
  OFFICER: 'Officer',
  ADMINISTRATOR: 'Administrator',
};

function nest(prefix, map) {
  return Object.fromEntries(Object.entries(map).map(([k, v]) => [k, v]));
}

function provisional(map) {
  return Object.fromEntries(Object.entries(map).map(([k, v]) => [k, `[hi] ${v}`]));
}

const en = {
  app: {
    name: 'CivicPulse',
    tagline: 'Report civic issues and track their resolution', // provisional DO-05
  },
  errors: nest('errors', errorsEn),
  timeline: nest('timeline', timeline),
  catalogue: {
    departments: nest('dept', departments),
    categories: nest('cat', categories),
  },
  status: nest('status', status),
  priority: nest('priority', priority),
  role: nest('role', role),
  shell: {
    skipToContent: 'Skip to content',
    cookiesDisabled: 'Cookies are disabled. Sign-in and preferences will not work.',
    sessionExpired: 'Your session has expired. Please sign in again.',
    signedOut: 'You have been signed out.',
  },
};

const hi = {
  app: {
    name: 'CivicPulse',
    tagline: '[hi] Report civic issues and track their resolution',
  },
  errors: nest('errors', errorsHi),
  timeline: provisional(timeline),
  catalogue: {
    departments: provisional(departments),
    categories: provisional(categories),
  },
  status: provisional(status),
  priority: provisional(priority),
  role: provisional(role),
  shell: provisional(en.shell),
};

const outDir = path.join(root, 'src', 'assets', 'i18n');
fs.writeFileSync(path.join(outDir, 'en.json'), JSON.stringify(en, null, 2) + '\n');
fs.writeFileSync(path.join(outDir, 'hi.json'), JSON.stringify(hi, null, 2) + '\n');

const catalogueCodes = Object.keys(errorsEn).filter((k) =>
  Object.prototype.hasOwnProperty.call(
    {
      AUTH_REQUIRED: 1,
      INVALID_CREDENTIALS: 1,
      ROLE_NOT_ALLOWED: 1,
      REPORT_NOT_AVAILABLE: 1,
      CSRF_INVALID: 1,
      REPORT_NOT_FOUND: 1,
      TRACKING_NOT_FOUND: 1,
      PAGE_NOT_FOUND: 1,
      STATUS_CONFLICT: 1,
      ASSIGN_STATUS_CONFLICT: 1,
      REJECT_STATUS_CONFLICT: 1,
      REPAIR_EVIDENCE_REQUIRED: 1,
      OFFICER_HAS_ACTIVE_WORK: 1,
      SUPPORT_INACTIVE: 1,
      VALIDATION_FAILED: 1,
      REPORT_DETAILS_INVALID: 1,
      CATEGORY_INVALID: 1,
      LINK_INVALID: 1,
      PHOTO_MISSING: 1,
      PHOTO_TOO_LARGE: 1,
      PHOTO_NOT_AN_IMAGE: 1,
      PHOTO_FORMAT_UNSUPPORTED: 1,
      PHOTO_DIMENSIONS_EXCEEDED: 1,
      PHOTO_UNREADABLE: 1,
      NOTE_REQUIRED_REASON: 1,
      NOTE_REQUIRED_UPDATE: 1,
      DEPARTMENT_INVALID: 1,
      OFFICER_INVALID: 1,
      OFFICER_UNKNOWN: 1,
      SUPPORT_OWN: 1,
      PAGE_INVALID: 1,
      STATUS_FILTER_INVALID: 1,
      AREA_INVALID: 1,
      MALFORMED_REQUEST: 1,
      EDIT_NOT_ALLOWED: 1,
      PAYLOAD_TOO_LARGE: 1,
      SERVICE_UNAVAILABLE: 1,
      INTERNAL_ERROR: 1,
    },
    k,
  ),
);

fs.writeFileSync(
  path.join(root, 'src', 'app', 'core', 'i18n-catalogue-codes.ts'),
  `/** Backend ErrorCodes.All stable codes for translation parity (IMP-087). */\n` +
    `export const CATALOGUE_ERROR_CODES = ${JSON.stringify(catalogueCodes, null, 2)} as const;\n` +
    `export const DEPARTMENT_CODES = ${JSON.stringify(Object.keys(departments), null, 2)} as const;\n` +
    `export const CATEGORY_CODES = ${JSON.stringify(Object.keys(categories), null, 2)} as const;\n`,
);

console.log('wrote i18n en/hi; catalogue codes', catalogueCodes.length);
