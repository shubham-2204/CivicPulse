/**
 * Reporting wizard rules: ordered Next/Back, step markers are not links,
 * ?category= preselects but does not skip Step 1, and duplicate suggestions
 * sit under the map on Step 3. Server validation stays authoritative.
 */
export const REPORT_WIZARD_RULES = {
  freeStepNavigation: false,
  skipServiceStepWhenCategoryQuery: false,
  duplicateSuggestionsPlacement: 'under-map-step-3' as const,
} as const;
