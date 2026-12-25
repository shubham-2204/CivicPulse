import { officerWorkQueryParams, parseOfficerWorkQuery } from './officer-work-query';

describe('officer work query', () => {
  it('parses status, q and page and omits defaults when writing', () => {
    const parsed = parseOfficerWorkQuery({
      get: (name) => ({ status: 'ASSIGNED', q: 'pothole', page: '2' })[name] ?? null,
    });
    expect(parsed).toEqual({ status: 'ASSIGNED', q: 'pothole', page: 2 });
    expect(officerWorkQueryParams({ status: '', q: '', page: 0 })).toEqual({});
    expect(officerWorkQueryParams(parsed)).toEqual({
      status: 'ASSIGNED',
      q: 'pothole',
      page: '2',
    });
  });
});
