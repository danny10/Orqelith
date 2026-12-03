import { describe, expect, it } from 'vitest';
import type { ManagedMember } from '../../core/api/organization-management.contracts';
import { Roles } from '../../core/auth/roles';
import { buildMemberBatchCommand } from './member-batch-command';
const row: ManagedMember = {
  usuarioId: 'user',
  organizacionId: 'org',
  organizacion: 'Synthetic',
  nombreCompleto: 'User',
  email: 'user@example.test',
  rol: Roles.operator,
  permisos: '',
  activa: true,
  usuarioActivo: true,
  emailConfirmado: true,
  membresiaVersion: 'v1',
};
const result = {
  kind: 'batch' as const,
  rows: [row],
  target: 'target',
  reason: 'Synthetic',
  omitted: 0,
};
describe('Membership command boundary', () => {
  it('blocks global account operations for an organization administrator', () => {
    expect(buildMemberBatchCommand('accountDisable', result, false)).toEqual({
      kind: 'blocked',
      clearRejected: true,
    });
  });
  it('preserves the membership version and distinct destination/state semantics', () => {
    expect(buildMemberBatchCommand('assign', result, false)).toEqual({
      kind: 'membership',
      mode: 'assign',
      selection: [{ organizacionId: 'org', usuarioId: 'user', membresiaVersion: 'v1' }],
      target: 'target',
      active: null,
      reason: 'Synthetic',
    });
    expect(buildMemberBatchCommand('disable', result, false)).toMatchObject({
      target: null,
      active: false,
    });
  });
});
