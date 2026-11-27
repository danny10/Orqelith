import { describe, expect, it } from 'vitest';
import {
  newPersonal,
  validPersonal,
  normalizePersonal,
  fullName,
  validPasswordPair,
} from './personal-data';
import { normalizeProvision } from './organization-management.contracts';
const profile = () => ({
  ...newPersonal(),
  primerNombre: ' Ana ',
  primerApellido: 'Pérez',
  tipoDocumento: 'CC',
  numeroDocumento: '12.345-678',
  sexo: 'F',
  fechaNacimiento: '1990-01-01',
});
describe('Registro personal', () => {
  it('normaliza documento y nombres conservando sexo y fecha', () => {
    const p = profile();
    expect(validPersonal(p)).toBe(true);
    expect(fullName(p)).toBe('Ana Pérez');
    expect(normalizePersonal(p)).toMatchObject({
      numeroDocumento: '12345678',
      sexo: 'F',
      fechaNacimiento: '1990-01-01',
    });
  });
  it('rechaza fecha futura y campos obligatorios vacíos', () => {
    expect(validPersonal(newPersonal())).toBe(false);
    expect(validPersonal({ ...profile(), fechaNacimiento: '2999-01-01' })).toBe(false);
    expect(validPersonal({ ...profile(), fechaNacimiento: '2020-02-31' })).toBe(false);
  });
  it('valida igualdad y política de contraseña', () => {
    expect(validPasswordPair(null, null, true)).toBe(true);
    expect(validPasswordPair(null, null, false)).toBe(false);
    expect(validPasswordPair('TestOnlyPassword123!', 'TestOnlyPassword123?', true)).toBe(false);
    expect(validPasswordPair('TestOnlyPassword123!', 'TestOnlyPassword123!', false)).toBe(true);
    expect(validPasswordPair('aaaaaaaaaaaa', 'aaaaaaaaaaaa', false)).toBe(false);
  });
  it('envía datos personales solo para creación y no para vinculación', () => {
    const base = {
      email: 'a@example.test',
      nombreCompleto: null,
      password: 'TestOnlyPassword123!',
      confirmarPassword: 'TestOnlyPassword123!',
      datosPersonales: profile(),
      vincularExistente: false,
      enviarInvitacion: false,
    };
    expect(normalizeProvision(base)).toMatchObject({
      nombreCompleto: 'Ana Pérez',
      confirmarPassword: base.password,
      datosPersonales: { numeroDocumento: '12345678' },
    });
    expect(normalizeProvision({ ...base, vincularExistente: true })).not.toHaveProperty(
      'datosPersonales',
    );
    expect(normalizeProvision({ ...base, vincularExistente: true })).not.toHaveProperty(
      'confirmarPassword',
    );
  });
});
