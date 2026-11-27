import { describe, expect, it } from 'vitest';
import { parseBirthDate, dateIso } from './calendar-date';
import { newPersonal, personalErrors } from '../../core/api/personal-data';
describe('Calendario de nacimiento', () => {
  it('converts Spanish dates to ISO without timezone shifts', () => {
    expect(parseBirthDate('19/06/1997')).toBe('1997-06-19');
    expect(dateIso(1997, 5, 19)).toBe('1997-06-19');
  });
  it('preserves invalid/incomplete text so it cannot be submitted as an empty date', () => {
    expect(
      personalErrors(newPersonal({ fechaNacimiento: parseBirthDate('19/06/') })).fechaNacimiento,
    ).toBeDefined();
  });
  it('rejects impossible dates and permits leap days', () => {
    expect(
      personalErrors(newPersonal({ fechaNacimiento: parseBirthDate('29/02/1997') }))
        .fechaNacimiento,
    ).toBeDefined();
    expect(
      personalErrors(newPersonal({ fechaNacimiento: parseBirthDate('29/02/2000') }))
        .fechaNacimiento,
    ).toBeUndefined();
  });
  it('accepts an intentionally blank optional date and rejects future dates', () => {
    expect(
      personalErrors(newPersonal({ fechaNacimiento: parseBirthDate('') })).fechaNacimiento,
    ).toBeUndefined();
    expect(
      personalErrors(newPersonal({ fechaNacimiento: '9999-01-01' })).fechaNacimiento,
    ).toBeDefined();
  });
});
