import { AbstractControl, ValidatorFn } from '@angular/forms';
import {
  profileAddressValidator,
  profileCityValidator,
  profileDateOfBirthValidator,
  profileDisplayNameValidator,
  profileNeighbourhoodValidator,
  profilePhoneValidator,
  profilePostalCodeValidator,
} from './profile-validators';

function codes(validator: ValidatorFn, value: string): string[] {
  const errors = validator({ value } as AbstractControl);
  return errors ? Object.keys(errors) : [];
}

describe('profile validators', () => {
  const today = '2026-12-18';

  it('accepts values within the profile field rules', () => {
    expect(codes(profileDisplayNameValidator(), 'Ada')).toEqual([]);
    expect(
      codes(
        profileDateOfBirthValidator(() => today),
        '2000-01-01',
      ),
    ).toEqual([]);
    expect(codes(profilePhoneValidator(), '98765 43210')).toEqual([]);
    expect(codes(profileAddressValidator(), 'Street')).toEqual([]);
    expect(codes(profileCityValidator(), 'Jaipur')).toEqual([]);
    expect(codes(profilePostalCodeValidator(), '302001')).toEqual([]);
    expect(codes(profileNeighbourhoodValidator(), 'Centre')).toEqual([]);
  });

  it('rejects a future date of birth, a malformed phone and a bad postal code', () => {
    expect(
      codes(
        profileDateOfBirthValidator(() => today),
        today,
      ),
    ).toEqual(['DATE_NOT_IN_PAST']);
    expect(codes(profilePhoneValidator(), '12')).toEqual(['INVALID_PHONE']);
    expect(codes(profilePostalCodeValidator(), '???')).toEqual(['INVALID_POSTAL_CODE']);
  });
});
