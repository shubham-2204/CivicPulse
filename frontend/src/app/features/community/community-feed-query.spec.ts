import { communityFeedQueryParams, parseCommunityFeedQuery } from './community-feed-query';

describe('community feed query', () => {
  it('treats a missing pair as valid so the server can apply home or city', () => {
    expect(parseCommunityFeedQuery({ get: () => null })).toEqual({
      lat: null,
      lon: null,
      radiusKm: null,
      invalid: false,
    });
  });

  it('rejects latitude without longitude and a radius outside 1 to 50', () => {
    expect(
      parseCommunityFeedQuery({
        get: (name) => (name === 'lat' ? '26.9' : null),
      }).invalid,
    ).toBe(true);
    expect(
      parseCommunityFeedQuery({
        get: (name) => (name === 'radiusKm' ? '51' : null),
      }).invalid,
    ).toBe(true);
  });

  it('writes only the API parameter names', () => {
    expect(communityFeedQueryParams({ lat: 26.9, lon: 75.8, radiusKm: 8 })).toEqual({
      lat: '26.9',
      lon: '75.8',
      radiusKm: '8',
    });
    expect(communityFeedQueryParams({ radiusKm: 5 })).toEqual({ radiusKm: '5' });
  });
});
