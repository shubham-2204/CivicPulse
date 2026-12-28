import { myReportsQueryParams, parseMyReportsQuery } from './my-reports-query';

describe('my reports query', () => {
  it('defaults to active tab and page 0', () => {
    expect(parseMyReportsQuery({ get: () => null })).toEqual({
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
    expect(parseMyReportsQuery({ get: (name) => map.get(name) ?? null })).toEqual({
      tab: 'deleted',
      status: 'REPORTED',
      q: 'pothole',
      page: 2,
    });
  });

  it('omits default active/page from query params', () => {
    expect(myReportsQueryParams({ tab: 'active', status: '', q: '', page: 0 })).toEqual({});
    expect(myReportsQueryParams({ tab: 'deleted', status: 'CLOSED', q: 'x', page: 1 })).toEqual({
      tab: 'deleted',
      status: 'CLOSED',
      q: 'x',
      page: '1',
    });
  });
});
