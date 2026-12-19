import { profileClientErrors } from './profile-client-errors';

describe('profileClientErrors (IMP-121)', () => {
  const today = '2026-12-18';
  const valid = {
    displayName: 'Ada',
    dateOfBirth: '2000-01-01',
    phone: '98765 43210',
    address: 'Street',
    city: 'Jaipur',
    postalCode: '302001',
    neighbourhood: 'Centre',
  };

  it('accepts values within BR-PRF-01', () => {
    expect(profileClientErrors(valid, today)).toEqual({});
  });

  it('rejects a future date of birth, a malformed phone and a bad postal code', () => {
    expect(
      profileClientErrors(
        { ...valid, dateOfBirth: '2026-12-18', phone: '12', postalCode: '???' },
        today,
      ),
    ).toEqual({
      dateOfBirth: ['DATE_NOT_IN_PAST'],
      phone: ['INVALID_PHONE'],
      postalCode: ['INVALID_POSTAL_CODE'],
    });
  });
});
