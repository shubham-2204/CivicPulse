import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

const PHONE = /^[0-9+\-() ]+$/;
const POSTAL = /^[0-9A-Za-z][0-9A-Za-z -]{0,15}$/;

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

export function profileErrorCodes(control: AbstractControl | null): string[] {
  return control?.errors ? Object.keys(control.errors) : [];
}
