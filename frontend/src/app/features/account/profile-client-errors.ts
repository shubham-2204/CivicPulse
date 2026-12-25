import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

const PHONE = /^[0-9+\-() ]+$/;
const POSTAL = /^[0-9A-Za-z][0-9A-Za-z -]{0,15}$/;

export interface ProfileClientValues {
  displayName: string;
  dateOfBirth: string;
  phone: string;
  address: string;
  city: string;
  postalCode: string;
  neighbourhood: string;
}

function text(value: unknown): string {
  return typeof value === 'string' ? value : '';
}

function controlValue(control: AbstractControl): string {
  return text(control.value);
}

/** Client checks matching BR-PRF-01 / ProfileValidator field codes. */
export function profileDisplayNameValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const name = controlValue(control).trim();
    if (!name) {
      return { REQUIRED: true };
    }
    if (name.length > 80) {
      return { TOO_LONG: true };
    }
    return null;
  };
}

export function profileDateOfBirthValidator(
  todayUtc = () => new Date().toISOString().slice(0, 10),
): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = controlValue(control);
    if (value && value >= todayUtc()) {
      return { DATE_NOT_IN_PAST: true };
    }
    return null;
  };
}

export function profilePhoneValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const phone = controlValue(control).trim();
    if (phone && (phone.length < 7 || phone.length > 24 || !PHONE.test(phone))) {
      return { INVALID_PHONE: true };
    }
    return null;
  };
}

export function profileAddressValidator(): ValidatorFn {
  return maxTrimmedLengthValidator(250);
}

export function profileCityValidator(): ValidatorFn {
  return maxTrimmedLengthValidator(80);
}

export function profilePostalCodeValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const postal = controlValue(control).trim();
    if (postal && (postal.length > 16 || !POSTAL.test(postal))) {
      return { INVALID_POSTAL_CODE: true };
    }
    return null;
  };
}

export function profileNeighbourhoodValidator(): ValidatorFn {
  return maxTrimmedLengthValidator(100);
}

function maxTrimmedLengthValidator(max: number): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    if (controlValue(control).trim().length > max) {
      return { TOO_LONG: true };
    }
    return null;
  };
}

export function profileFieldCodes(control: AbstractControl | null): string[] {
  return control?.errors ? Object.keys(control.errors) : [];
}

function codesFor(value: string, validator: ValidatorFn): string[] {
  const errors = validator({ value } as AbstractControl);
  return errors ? Object.keys(errors) : [];
}

export function profileClientErrors(
  values: ProfileClientValues,
  todayUtc: string,
): Record<string, string[]> {
  const errors: Record<string, string[]> = {};
  const checks: [keyof ProfileClientValues, ValidatorFn][] = [
    ['displayName', profileDisplayNameValidator()],
    ['dateOfBirth', profileDateOfBirthValidator(() => todayUtc)],
    ['phone', profilePhoneValidator()],
    ['address', profileAddressValidator()],
    ['city', profileCityValidator()],
    ['postalCode', profilePostalCodeValidator()],
    ['neighbourhood', profileNeighbourhoodValidator()],
  ];
  for (const [field, validator] of checks) {
    const codes = codesFor(values[field], validator);
    if (codes.length) {
      errors[field] = codes;
    }
  }
  return errors;
}
