import { describe, expect, it } from 'vitest';
import { togglePermissions } from './permission-picker.component';
import { OPERATOR_PERMISSIONS } from '../../core/api/organization-management.contracts';
describe('Selector de permisos', () => {
  it('permite otorgar una acción sin otorgar el permiso general ni otras acciones', () => {
    expect(togglePermissions([], ['cobros.create', 'pagos.abono'])).toEqual([
      'cobros.create',
      'pagos.abono',
    ]);
    expect(togglePermissions(['cobros.create', 'pagos.abono'], ['cobros.create'])).toEqual([
      'pagos.abono',
    ]);
  });
  it('selects and clears the entire authorized allowlist', () => {
    const all = togglePermissions([], OPERATOR_PERMISSIONS);
    expect(all).toEqual([...OPERATOR_PERMISSIONS]);
    expect(togglePermissions(all, OPERATOR_PERMISSIONS)).toEqual([]);
  });
  it('supports mixed module selection and does not grant unauthorized keys', () => {
    expect(
      togglePermissions(['cobros.read'], ['cobros.read', 'cobros.write', 'usuarios.manage']),
    ).toEqual(['cobros.read', 'cobros.write']);
    expect(
      togglePermissions(
        ['cobros.read', 'cobros.write', 'pagos.read'],
        ['cobros.read', 'cobros.write'],
      ),
    ).toEqual(['pagos.read']);
  });
});
