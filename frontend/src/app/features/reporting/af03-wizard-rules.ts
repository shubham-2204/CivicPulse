/**
 * AF-03 reporting wizard rules, decided by the owner under OD-4 (TRD §33.7):
 * ordered Next/Back, step markers are not links, ?category= preselects but does
 * not skip Step 1, and duplicate suggestions sit under the map on Step 3.
 * Server validation stays authoritative.
 */
export const Af03WizardRules = {
  freeStepNavigation: false,
  skipServiceStepWhenCategoryQuery: false,
  duplicateSuggestionsPlacement: 'under-map-step-3' as const,
} as const;
