import { REPORT_WIZARD_RULES } from './report-wizard-rules';

describe('report wizard rules', () => {
  it('keeps ordered steps, category preselect without skip, and map-step suggestions', () => {
    expect(REPORT_WIZARD_RULES.freeStepNavigation).toBe(false);
    expect(REPORT_WIZARD_RULES.skipServiceStepWhenCategoryQuery).toBe(false);
    expect(REPORT_WIZARD_RULES.duplicateSuggestionsPlacement).toBe('under-map-step-3');
  });
});
