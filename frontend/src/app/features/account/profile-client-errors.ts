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

/** Client checks matching BR-PRF-01 / ProfileValidator field codes. */
export function profileClientErrors(
  values: ProfileClientValues,
  todayUtc: string,
): Record<string, string[]> {
  const errors: Record<string, string[]> = {};
  const name = values.displayName.trim();
  if (!name) {
    errors['displayName'] = ['REQUIRED'];
  } else if (name.length > 80) {
    errors['displayName'] = ['TOO_LONG'];
  }
  if (values.dateOfBirth && values.dateOfBirth >= todayUtc) {
    errors['dateOfBirth'] = ['DATE_NOT_IN_PAST'];
  }
  const phone = values.phone.trim();
  if (phone && (phone.length < 7 || phone.length > 24 || !PHONE.test(phone))) {
    errors['phone'] = ['INVALID_PHONE'];
  }
  if (values.address.trim().length > 250) {
    errors['address'] = ['TOO_LONG'];
  }
  if (values.city.trim().length > 80) {
    errors['city'] = ['TOO_LONG'];
  }
  const postal = values.postalCode.trim();
  if (postal && (postal.length > 16 || !POSTAL.test(postal))) {
    errors['postalCode'] = ['INVALID_POSTAL_CODE'];
  }
  if (values.neighbourhood.trim().length > 100) {
    errors['neighbourhood'] = ['TOO_LONG'];
  }
  return errors;
}
