import { describe, expect, it } from 'vitest';
import { Roles } from '../../core/auth/roles';
import { describeMemberAccess } from './member-access-presentation';
import { displayOrganizationField } from './organization-field-presentation';

describe('Organization presentation', () => {
  it('uses the corporate permission labels and does not expose unknown raw keys', () => {
    const result = describeMemberAccess({
      rol: Roles.operator,
      activa: true,
      permisos: ['cobros.read', 'unknown.internal'],
    });
    expect(result).toContain('Cobros: Consultar cobros');
    expect(result).toContain('Permisos no identificados: 1');
    expect(result).not.toContain('unknown.internal');
  });
  it('resolves known catalog values and preserves historical values', () => {
    expect(displayOrganizationField('pais', 'CO')).toBe('Colombia');
    expect(displayOrganizationField('pais', 'ZZ')).toBe('ZZ');
    expect(displayOrganizationField('pais', null)).toBe('No registrado');
  });
});
