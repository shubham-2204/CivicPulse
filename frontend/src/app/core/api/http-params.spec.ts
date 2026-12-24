import { httpParams } from './http-params';

describe('httpParams', () => {
  it('omits null, undefined, and empty strings', () => {
    const params = httpParams({
      status: '',
      q: null,
      categoryId: undefined,
      page: 0,
    });
    expect(params.keys()).toEqual(['page']);
    expect(params.get('page')).toBe('0');
  });

  it('keeps zero, false, and non-empty strings', () => {
    const params = httpParams({
      enabled: false,
      departmentId: 0,
      q: 'pothole',
    });
    expect(params.get('enabled')).toBe('false');
    expect(params.get('departmentId')).toBe('0');
    expect(params.get('q')).toBe('pothole');
  });
});
