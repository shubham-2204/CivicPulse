import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const root = path.join(__dirname, '..');

const catalogueErrorCodes = [
  'AUTH_REQUIRED',
  'INVALID_CREDENTIALS',
  'ROLE_NOT_ALLOWED',
  'REPORT_NOT_AVAILABLE',
  'CSRF_INVALID',
  'REPORT_NOT_FOUND',
  'TRACKING_NOT_FOUND',
  'PAGE_NOT_FOUND',
  'STATUS_CONFLICT',
  'ASSIGN_STATUS_CONFLICT',
  'REJECT_STATUS_CONFLICT',
  'REPAIR_EVIDENCE_REQUIRED',
  'OFFICER_HAS_ACTIVE_WORK',
  'SUPPORT_INACTIVE',
  'VALIDATION_FAILED',
  'REPORT_DETAILS_INVALID',
  'CATEGORY_INVALID',
  'LINK_INVALID',
  'PHOTO_MISSING',
  'PHOTO_TOO_LARGE',
  'PHOTO_NOT_AN_IMAGE',
  'PHOTO_FORMAT_UNSUPPORTED',
  'PHOTO_DIMENSIONS_EXCEEDED',
  'PHOTO_UNREADABLE',
  'NOTE_REQUIRED_REASON',
  'NOTE_REQUIRED_UPDATE',
  'DEPARTMENT_INVALID',
  'OFFICER_INVALID',
  'OFFICER_UNKNOWN',
  'SUPPORT_OWN',
  'PAGE_INVALID',
  'STATUS_FILTER_INVALID',
  'AREA_INVALID',
  'MALFORMED_REQUEST',
  'EDIT_NOT_ALLOWED',
  'PAYLOAD_TOO_LARGE',
  'SERVICE_UNAVAILABLE',
  'INTERNAL_ERROR',
];

const departmentCodes = [
  'ROADS',
  'STREET_LIGHTING',
  'SANITATION',
  'WATER_SERVICES',
  'SEWERAGE_DRAINAGE',
  'ANIMAL_CONTROL',
  'ENFORCEMENT_VIGILANCE',
  'HORTICULTURE',
  'PUBLIC_HEALTH',
];

const categoryCodes = [
  'ROADS',
  'STREETLIGHTS',
  'GARBAGE',
  'WATER_SUPPLY',
  'DRAINAGE',
  'SEWER_OVERFLOW',
  'WATERLOGGING',
  'STRAY_ANIMALS',
  'DEAD_ANIMAL_REMOVAL',
  'ENCROACHMENT',
  'ILLEGAL_HOARDINGS',
  'PARKS_AND_GARDENS',
  'FALLEN_TREES',
  'PUBLIC_TOILETS',
  'MOSQUITO_CONTROL',
  'DAMAGED_FOOTPATHS',
];

function formatStringTuple(items) {
  return `[\n${items.map((item) => `  '${item}',`).join('\n')}\n] as const`;
}

fs.writeFileSync(
  path.join(root, 'src', 'app', 'core', 'i18n-catalogue-codes.ts'),
  `/** Backend ErrorCodes.All stable codes for translation parity (IMP-087). */\n` +
    `export const CATALOGUE_ERROR_CODES = ${formatStringTuple(catalogueErrorCodes)};\n` +
    `export const DEPARTMENT_CODES = ${formatStringTuple(departmentCodes)};\n` +
    `export const CATEGORY_CODES = ${formatStringTuple(categoryCodes)};\n\n` +
    `export type CatalogueCategoryCode = (typeof CATEGORY_CODES)[number];\n`,
);

function flatten(node, prefix = '') {
  const out = {};
  for (const [key, value] of Object.entries(node)) {
    const full = prefix ? `${prefix}.${key}` : key;
    if (value && typeof value === 'object' && !Array.isArray(value)) {
      Object.assign(out, flatten(value, full));
    } else {
      out[full] = String(value ?? '');
    }
  }
  return out;
}

const i18nDir = path.join(root, 'src', 'assets', 'i18n');
const en = flatten(JSON.parse(fs.readFileSync(path.join(i18nDir, 'en.json'), 'utf8')));
const hi = flatten(JSON.parse(fs.readFileSync(path.join(i18nDir, 'hi.json'), 'utf8')));

const enKeys = Object.keys(en).sort();
const hiKeys = Object.keys(hi).sort();
if (JSON.stringify(enKeys) !== JSON.stringify(hiKeys)) {
  throw new Error('Translation key mismatch between en.json and hi.json.');
}

console.log(
  `validated i18n parity (${enKeys.length} keys); wrote i18n-catalogue-codes.ts (${catalogueErrorCodes.length} error codes)`,
);
