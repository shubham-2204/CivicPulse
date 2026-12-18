import { adminReportsQueryParams, parseAdminReportsQuery } from './pd01-admin-reports-query';

describe('pd01-admin-reports-query (IMP-135)', () => {
  it('parses status, category, search and page', () => {
    const parsed = parseAdminReportsQuery({
      get: (name) =>
        ({ status: 'REPORTED', categoryId: '1', q: 'pothole', page: '2' })[name] ?? null,
    });
    expect(parsed).toEqual({
      status: 'REPORTED',
      categoryId: '1',
      q: 'pothole',
      page: 2,
    });
  });

  it('omits empty defaults when writing query params', () => {
    expect(adminReportsQueryParams({ status: '', categoryId: '', q: '', page: 0 })).toEqual({});
    expect(
      adminReportsQueryParams({
        status: 'CLOSED',
        categoryId: '3',
        q: 'drain',
        page: 1,
      }),
    ).toEqual({
      status: 'CLOSED',
      categoryId: '3',
      q: 'drain',
      page: '1',
    });
  });
});
