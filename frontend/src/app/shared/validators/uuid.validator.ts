import { AbstractControl, ValidationErrors } from '@angular/forms';

const UUID_PATTERN = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

export function isValidUuid(value: string | null | undefined): boolean {
  return typeof value === 'string' && UUID_PATTERN.test(value.trim());
}

/** Valida que el control tenga formato de identificador único (UUID). */
export function uuidValidator(control: AbstractControl): ValidationErrors | null {
  const value = control.value;
  if (value === null || value === undefined || String(value).trim() === '') {
    return null;
  }
  return isValidUuid(String(value)) ? null : { uuid: true };
}
