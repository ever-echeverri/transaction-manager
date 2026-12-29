import { FormControl } from '@angular/forms';
import { isValidUuid, uuidValidator } from './uuid.validator';

describe('uuidValidator', () => {
  it('accepts a valid UUID in any case and surrounding spaces', () => {
    expect(isValidUuid('3fa85f64-5717-4562-b3fc-2c963f66afa6')).toBe(true);
    expect(isValidUuid('  3FA85F64-5717-4562-B3FC-2C963F66AFA6  ')).toBe(true);
  });

  it('rejects malformed values', () => {
    expect(isValidUuid('not-a-uuid')).toBe(false);
    expect(isValidUuid('3fa85f64-5717-4562-b3fc')).toBe(false);
    expect(isValidUuid('3fa85f64-5717-4562-b3fc-2c963f66afa6x')).toBe(false);
    expect(isValidUuid(null)).toBe(false);
    expect(isValidUuid('')).toBe(false);
  });

  it('lets required handle empty values and flags invalid formats', () => {
    const control = new FormControl('');
    expect(uuidValidator(control)).toBeNull();
    control.setValue('abc');
    expect(uuidValidator(control)).toEqual({ uuid: true });
    control.setValue('3fa85f64-5717-4562-b3fc-2c963f66afa6');
    expect(uuidValidator(control)).toBeNull();
  });
});
