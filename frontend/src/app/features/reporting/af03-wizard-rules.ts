/**
 * AF-03 provisional wizard rules (open owner decision).
 * Until the owner decides: DESIGN §14.6 baseline only — ordered Next/Back,
 * markers are not links, ?category= preselects but does not skip step 1,
 * duplicate suggestions sit under the map on step 3 (DESIGN provisional).
 * Never treat these as approved product behaviour.
 */
export const Af03WizardRules = {
  freeStepNavigation: false,
  skipServiceStepWhenCategoryQuery: false,
  duplicateSuggestionsPlacement: 'under-map-step-3' as const,
} as const;
