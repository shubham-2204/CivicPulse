import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

/** Client mirror of RegisterCitizenValidator / PasswordRule (TRD §22.2). */
export function displayNameValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = typeof control.value === 'string' ? control.value.trim() : '';
    if (value.length === 0 || value.length > 80) {
      return { displayName: true };
    }
    return null;
  };
}

export function emailValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = typeof control.value === 'string' ? control.value.trim() : '';
    if (value.length === 0 || value.length > 190 || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value)) {
      return { email: true };
    }
    return null;
  };
}

export function passwordRuleValidator(
  minLength: number,
  maxLength: number,
  maxUtf8Bytes: number,
): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = typeof control.value === 'string' ? control.value : '';
    if (
      value.length < minLength ||
      value.length > maxLength ||
      new TextEncoder().encode(value).length > maxUtf8Bytes
    ) {
      return { passwordRule: true };
    }
    return null;
  };
}

export function passwordMatchValidator(passwordKey: string, confirmationKey: string): ValidatorFn {
  return (group: AbstractControl): ValidationErrors | null => {
    const password = group.get(passwordKey)?.value;
    const confirmation = group.get(confirmationKey)?.value;
    if (password !== confirmation) {
      group.get(confirmationKey)?.setErrors({ passwordMatch: true });
      return { passwordMatch: true };
    }
    const confirmationControl = group.get(confirmationKey);
    if (confirmationControl?.hasError('passwordMatch')) {
      const rest = { ...(confirmationControl.errors ?? {}) };
      delete rest['passwordMatch'];
      confirmationControl.setErrors(Object.keys(rest).length ? rest : null);
    }
    return null;
  };
}

export function firstFieldMessage(
  errors: Record<string, string[]> | undefined,
  field: string,
): string | null {
  const messages = errors?.[field];
  return messages?.[0] ?? null;
}
