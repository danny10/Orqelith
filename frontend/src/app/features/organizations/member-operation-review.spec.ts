import { describe, expect, it } from 'vitest';
import type { Paged } from '../../core/api/contracts';
import type { ManagedMember } from '../../core/api/organization-management.contracts';
import { Roles } from '../../core/auth/roles';
import {
  prepareMemberReview,
  resolveMemberReview,
  RejectedOperation,
} from './member-operation-review';
import { memberRoleOptions } from './member-selection';

const member = (user: string, active = true): ManagedMember => ({
  usuarioId: user,
  organizacionId: 'org',
  organizacion: 'Empresa',
  nombreCompleto: user,
  email: `${user}@example.test`,
  rol: Roles.operator,
  permisos: 'cobros.read',
  activa: active,
  usuarioActivo: true,
  emailConfirmado: true,
  membresiaVersion: 'v1',
  version: 'u1',
});
const page = (rows: ManagedMember[]): Paged<ManagedMember> => ({
  pagina: 1,
  tamanoPagina: 20,
  totalRegistros: rows.length,
  totalPaginas: 1,
  registros: rows,
});
const draft = (rows: ManagedMember[]): RejectedOperation => ({
  key: 'context',
  mode: 'disable',
  page: 1,
  criteria: {},
  size: 20,
  rows,
  result: { kind: 'batch', rows, target: '', reason: 'Motivo de prueba', omitted: 0 },
});
const describeAccess = () => 'Acceso';

describe('Member conflict review boundary', () => {
  it('requires complete, uniquely identified authorized selection', () => {
    const a = member('a'),
      b = member('b');
    expect(
      prepareMemberReview(draft([a, b]), page([a]), true, () => true, describeAccess).kind,
    ).toBe('blocked');
    expect(
      prepareMemberReview(draft([a]), page([a, a]), true, () => true, describeAccess).kind,
    ).toBe('blocked');
    expect(prepareMemberReview(draft([a]), page([a]), true, () => false, describeAccess).kind).toBe(
      'blocked',
    );
  });
  it('never writes or asks for a new choice when the desired state is already reached', () => {
    const a = member('a');
    expect(
      prepareMemberReview(draft([a]), page([member('a', false)]), true, () => true, describeAccess)
        .kind,
    ).toBe('alreadyReached');
  });
  it('preserves original selection and current version and requires an explicit choice', () => {
    const a = member('a');
    const latest = { ...a, membresiaVersion: 'v2' };
    const result = prepareMemberReview(
      draft([a]),
      page([member('other'), latest]),
      true,
      () => true,
      describeAccess,
    );
    expect(result.kind).toBe('review');
    if (result.kind !== 'review') throw new Error('Expected review');
    expect(result.rows).toEqual([latest]);
    expect(result.plan.conflicts).toEqual(['0']);
    expect(result.result).toMatchObject({
      kind: 'batch',
      rows: [latest],
      reason: 'Motivo de prueba',
    });
  });
  it('retains role options and order', () => {
    expect(memberRoleOptions(false).map((x) => x.value)).toEqual(['Operador']);
    expect(memberRoleOptions(true).map((x) => x.value)).toEqual([
      'Operador',
      'Consulta',
      'AdministradorEmpresa',
    ]);
  });
});

describe('Member review resolution', () => {
  it('rejects a role not available to the current administrator', () => {
    const row = member('a');
    const result = {
      kind: 'edit' as const,
      member: row,
      change: { rol: Roles.operator, permisos: [], activa: true },
    };
    expect(
      resolveMemberReview('edit', result, new Map([['access', [Roles.companyAdmin, '', true]]]), [
        Roles.operator,
      ]).kind,
    ).toBe('invalid');
    expect(
      resolveMemberReview(
        'edit',
        result,
        new Map([['access', [Roles.operator, 'cobros.read', false]]]),
        [Roles.operator],
      ),
    ).toMatchObject({
      kind: 'resolved',
      result: { change: { rol: Roles.operator, permisos: ['cobros.read'], activa: false } },
    });
  });
  it('requires every not-yet-completed row to be confirmed', () => {
    const operation = draft([member('a'), member('b')]).result;
    expect(resolveMemberReview('disable', operation, new Map([['0', ['confirm']]]), []).kind).toBe(
      'cancelled',
    );
    expect(
      resolveMemberReview(
        'disable',
        operation,
        new Map([
          ['0', ['confirm']],
          ['1', ['confirm']],
        ]),
        [],
      ).kind,
    ).toBe('resolved');
  });
});
