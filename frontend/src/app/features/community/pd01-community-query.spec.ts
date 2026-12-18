import { communityQueryParams, parseCommunityQuery } from './pd01-community-query';

describe('PD-01 community query (IMP-156)', () => {
  it('treats a missing pair as valid so the server can apply home or city', () => {
    expect(parseCommunityQuery({ get: () => null })).toEqual({
      lat: null,
      lon: null,
      radiusKm: null,
      invalid: false,
    });
  });

  it('rejects latitude without longitude and a radius outside 1 to 50', () => {
    expect(
      parseCommunityQuery({
        get: (name) => (name === 'lat' ? '26.9' : null),
      }).invalid,
    ).toBe(true);
    expect(
      parseCommunityQuery({
        get: (name) => (name === 'radiusKm' ? '51' : null),
      }).invalid,
    ).toBe(true);
  });

  it('writes only the API parameter names', () => {
    expect(communityQueryParams({ lat: 26.9, lon: 75.8, radiusKm: 8 })).toEqual({
      lat: '26.9',
      lon: '75.8',
      radiusKm: '8',
    });
    expect(communityQueryParams({ radiusKm: 5 })).toEqual({ radiusKm: '5' });
  });
});
