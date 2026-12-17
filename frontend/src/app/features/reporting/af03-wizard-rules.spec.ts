import { Af03WizardRules } from './af03-wizard-rules';

describe('Af03WizardRules (IMP-123/124)', () => {
  it('keeps the DESIGN baseline provisional defaults while AF-03 is open', () => {
    expect(Af03WizardRules.freeStepNavigation).toBe(false);
    expect(Af03WizardRules.skipServiceStepWhenCategoryQuery).toBe(false);
    expect(Af03WizardRules.duplicateSuggestionsPlacement).toBe('under-map-step-3');
  });
});
