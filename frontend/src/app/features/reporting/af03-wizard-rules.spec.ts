import { Af03WizardRules } from './af03-wizard-rules';

describe('Af03WizardRules (IMP-123/124, OD-4)', () => {
  it('holds the decided wizard rules', () => {
    expect(Af03WizardRules.freeStepNavigation).toBe(false);
    expect(Af03WizardRules.skipServiceStepWhenCategoryQuery).toBe(false);
    expect(Af03WizardRules.duplicateSuggestionsPlacement).toBe('under-map-step-3');
  });
});
