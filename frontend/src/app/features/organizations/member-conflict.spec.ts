import { describe, expect, it } from 'vitest';
import { ManagedMember } from '../../core/api/organization-management.contracts';
import { newPersonal } from '../../core/api/personal-data';
import { resolveMerge } from '../../shared/ui/concurrency-merge';
import {
  accountFields,
  batchStateAlreadyReached,
  findEditableAccount,
  accountReviewPlan,
  memberAccessPlan,
  refreshMemberSelection,
  reviewedAccount,
  sameMemberIdentity,
} from './member-conflict';

const member: ManagedMember = {
  usuarioId: 'user',
  organizacionId: 'org',
  organizacion: 'Empresa',
  nombreCompleto: 'Usuario',
  email: 'test@example.test',
  rol: 'Operador',
  permisos: 'clientes.read',
  activa: true,
  usuarioActivo: true,
  emailConfirmado: true,
};

describe('Member recovery', () => {
  it('keeps independent changes in a personal account', () => {
    const original = newPersonal({ primerNombre: 'Ana', telefono: '123' });
    const draft = { ...original, primerNombre: 'María' };
    const current = { ...original, telefono: '456' };
    const result = reviewedAccount(
      current,
      resolveMerge(accountReviewPlan(original, draft, current), new Map()),
    );
    expect(result).toEqual({ ...current, primerNombre: 'María' });
  });
  it('keeps the document fields together', () => {
    const original = newPersonal({
      paisDocumento: 'CO',
      tipoDocumento: 'CC',
      numeroDocumento: '1',
    });
    const draft = { ...original, numeroDocumento: '2' };
    const current = { ...original, paisDocumento: 'MX', tipoDocumento: 'CURP' };
    const plan = accountReviewPlan(original, draft, current);
    expect(plan.conflicts).toEqual(['document']);
    expect(
      reviewedAccount(current, resolveMerge(plan, new Map([['document', 'current']]))),
    ).toEqual(current);
  });
  it('does not substitute another membership and retains the account phone fallback', () => {
    expect(sameMemberIdentity(member, { ...member, organizacionId: 'other' })).toBe(false);
    expect(sameMemberIdentity(member, { ...member, usuarioId: 'other' })).toBe(false);
    expect(accountFields({ ...member, telefono: '123' }).telefono).toBe('123');
  });
  it('requires an explicit decision for the entire role, permissions and state group', () => {
    const plan = memberAccessPlan(
      member,
      { rol: 'Operador', permisos: ['cobros.read'], activa: false },
      { ...member, permisos: 'pagos.read' },
      (change) => change.rol,
    );
    expect(plan.conflicts).toEqual(['access']);
    expect(() => resolveMerge(plan, new Map())).toThrow();
    expect(resolveMerge(plan, new Map([['access', 'current']])).get('access')).toEqual([
      'Operador',
      'pagos.read',
      true,
    ]);
    expect(resolveMerge(plan, new Map([['access', 'draft']])).get('access')).toEqual([
      'Operador',
      'cobros.read',
      false,
    ]);
  });
  it('does not shrink or expand a rejected batch', () => {
    const second = { ...member, usuarioId: 'second' };
    const replacement = { ...member, organizacionId: 'different' };
    expect(refreshMemberSelection([member, second], [member], false)).toBeNull();
    expect(refreshMemberSelection([member], [replacement], false)).toBeNull();
    expect(refreshMemberSelection([member], [member, member], false)).toBeNull();
    expect(refreshMemberSelection([member, member], [member], false)).toBeNull();
    const latest = { ...member, membresiaVersion: 'v2' };
    expect(refreshMemberSelection([member], [second, latest], false)).toEqual([latest]);
  });
  it('does not treat a different order of permissions as a conflict', () => {
    const original = { ...member, permisos: 'clientes.read,pagos.read' };
    const plan = memberAccessPlan(
      original,
      { rol: 'Operador', permisos: ['pagos.read', 'clientes.read'], activa: true },
      original,
      () => 'Operador',
    );
    expect(plan.conflicts).toEqual([]);
  });
});

describe('Batch state recovery', () => {
  it('acknowledges the requested state without reversing it', () => {
    expect(batchStateAlreadyReached('disable', { ...member, activa: false })).toBe(true);
    expect(batchStateAlreadyReached('disable', member)).toBe(false);
    expect(batchStateAlreadyReached('enable', member)).toBe(true);
    expect(batchStateAlreadyReached('assign', member)).toBe(false);
  });
  it('does not confuse an automatic suspension with a manual account disable', () => {
    const suspended = { ...member, usuarioActivo: false, suspendidoPorOrganizacion: true };
    expect(batchStateAlreadyReached('accountDisable', suspended)).toBe(false);
    expect(
      batchStateAlreadyReached('accountDisable', {
        ...suspended,
        suspendidoPorOrganizacion: false,
      }),
    ).toBe(true);
  });
});

describe('Editable account projection', () => {
  it('requires the exact identity and a fresh editable projection', () => {
    const latest = {
      ...member,
      version: 'v2',
      datosPersonales: newPersonal({ primerNombre: 'Ana' }),
    };
    expect(findEditableAccount(member, [latest])).toBe(latest);
    expect(findEditableAccount(member, [{ ...latest, organizacionId: 'other' }])).toBeNull();
    expect(findEditableAccount(member, [latest, latest])).toBeNull();
    expect(findEditableAccount(member, [{ ...latest, datosPersonales: null }])).toBeNull();
    expect(findEditableAccount(member, [{ ...latest, version: null }])).toBeNull();
  });
  it('does not fabricate a country or split the display name for historical accounts', () => {
    const fields = accountFields(member);
    expect(fields.primerNombre).toBeNull();
    expect(fields.primerApellido).toBeNull();
    expect(fields.paisDocumento).toBeNull();
  });
});
