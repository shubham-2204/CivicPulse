import { parseReportsQuery, reportsQueryParams } from './pd01-reports-query';

describe('PD-01 reports query (IMP-126)', () => {
  it('defaults to active tab and page 0', () => {
    expect(parseReportsQuery({ get: () => null })).toEqual({
      tab: 'active',
      status: '',
      q: '',
      page: 0,
    });
  });

  it('parses deleted tab, status, q and page', () => {
    const map = new Map([
      ['tab', 'deleted'],
      ['status', 'REPORTED'],
      ['q', 'pothole'],
      ['page', '2'],
    ]);
    expect(parseReportsQuery({ get: (name) => map.get(name) ?? null })).toEqual({
      tab: 'deleted',
      status: 'REPORTED',
      q: 'pothole',
      page: 2,
    });
  });

  it('omits default active/page from query params', () => {
    expect(reportsQueryParams({ tab: 'active', status: '', q: '', page: 0 })).toEqual({});
    expect(reportsQueryParams({ tab: 'deleted', status: 'CLOSED', q: 'x', page: 1 })).toEqual({
      tab: 'deleted',
      status: 'CLOSED',
      q: 'x',
      page: '1',
    });
  });
});
