import type { Paged } from '../../core/api/contracts';
import type {
  ManagedMember,
  ManagedFilter,
  MemberChange,
} from '../../core/api/organization-management.contracts';
import type { MemberMode, MemberDialogResult } from './member-operation-types';
import {
  memberAccessPlan,
  refreshMemberSelection,
  sameMemberIdentity,
  batchStateAlreadyReached,
} from './member-conflict';
import { membershipsOf } from './member-selection';
import { MergePlan, MergeScalar, planMerge } from '../../shared/ui/concurrency-merge';

export type OperationResult = Exclude<MemberDialogResult, { kind: 'open' }>;
export type RejectedOperation = {
  key: string;
  mode: MemberMode;
  rows: ManagedMember[];
  result: OperationResult;
  page: number;
  criteria: ManagedFilter;
  size: number;
};

export type MemberReview =
  | { kind: 'blocked'; message: string }
  | { kind: 'alreadyReached'; message: string }
  | { kind: 'review'; rows: ManagedMember[]; result: OperationResult; plan: MergePlan<string> };

/** Prepare the existing review intent without invoking a write or opening a dialog. */
export function prepareMemberReview(
  d: RejectedOperation,
  data: Paged<ManagedMember>,
  global: boolean,
  canManage: (member: ManagedMember) => boolean,
  describeAccess: (change: MemberChange) => string,
): MemberReview {
  const fail = (message: string): MemberReview => ({ kind: 'blocked', message });
  if (data.pagina !== d.page) return fail('La página consultada cambió. El borrador se conserva.');
  const members = data.registros.flatMap(membershipsOf);
  const current = (original: ManagedMember) =>
    members.find((row) => sameMemberIdentity(original, row));
  let plan: MergePlan<string>;
  let rows: ManagedMember[];
  let result: OperationResult;
  if (d.result.kind === 'edit') {
    const latest = current(d.result.member);
    if (!latest?.membresiaVersion || !canManage(latest) || latest.organizacionActiva === false)
      return fail('No se recuperó la misma membresía autorizada.');
    rows = [latest];
    result = { ...d.result, member: latest };
    plan = memberAccessPlan(d.result.member, d.result.change, latest, (change) =>
      describeAccess(change),
    );
  } else {
    const previous = d.result;
    const accountMode = d.mode === 'accountDisable' || d.mode === 'accountEnable';
    if (accountMode && !global) return fail('Ya no tienes autorización para gestionar cuentas.');
    const chosen = refreshMemberSelection(
      previous.rows,
      accountMode ? data.registros : members,
      accountMode,
    );
    if (!chosen)
      return fail('No se recuperó la selección completa. No se aplicará un lote parcial.');
    const eligible = (row: ManagedMember) =>
      canManage(row) &&
      (accountMode
        ? !!row.version &&
          (d.mode === 'accountEnable'
            ? !row.usuarioActivo
            : row.usuarioActivo || row.suspendidoPorOrganizacion === true)
        : !!row.membresiaVersion &&
          row.organizacionActiva !== false &&
          (d.mode === 'assign'
            ? row.activa && row.usuarioActivo
            : d.mode === 'enable'
              ? !row.activa
              : row.activa));
    const alreadyReached = (row: ManagedMember) =>
      canManage(row) &&
      (accountMode ? !!row.version : !!row.membresiaVersion && row.organizacionActiva !== false) &&
      batchStateAlreadyReached(d.mode, row);
    if (!chosen.every((row) => eligible(row) || alreadyReached(row)))
      return fail(
        'Al menos un registro dejó de ser elegible o perdió su versión. No se modificará parcialmente el lote.',
      );
    const selectedUsers = new Set(chosen.map((row) => row.usuarioId));
    const identities = new Set(
      chosen.map((row) => JSON.stringify([row.usuarioId, row.organizacionId])),
    );
    rows = accountMode
      ? chosen
      : data.registros.filter(
          (row) =>
            selectedUsers.has(row.usuarioId) &&
            membershipsOf(row).some((member) =>
              identities.has(JSON.stringify([member.usuarioId, member.organizacionId])),
            ),
        );
    if (
      d.mode === 'assign' &&
      rows.some((row) =>
        membershipsOf(row).some((member) => member.organizacionId === previous.target),
      )
    )
      return fail('Al menos una cuenta ya está asociada al destino. No se repetirá la asignación.');
    if (chosen.every(alreadyReached)) {
      return {
        kind: 'alreadyReached',
        message:
          'Todos los registros seleccionados ya tienen el estado solicitado. No se enviará otra modificación.',
      };
    }
    result = { ...previous, rows: chosen };
    const display = (row: ManagedMember) =>
      accountMode
        ? row.usuarioActivo
          ? 'Cuenta activa'
          : row.suspendidoPorOrganizacion
            ? 'Suspendida por organización'
            : 'Cuenta inactiva'
        : describeAccess({
            rol: row.rol,
            permisos: row.permisos.split(',').filter(Boolean),
            activa: row.activa,
          });
    plan = planMerge<string>(
      chosen.flatMap((row, index) =>
        alreadyReached(row)
          ? []
          : [
              {
                key: String(index),
                label: `${row.nombreCompleto} · ${row.organizacion}`,
                original: ['original'],
                draft: ['confirm'],
                current: ['current'],
                originalDisplay: display(previous.rows[index]),
                draftDisplay: 'Confirmar la operación con los datos actuales',
                currentDisplay: display(row),
                requireChoice: true,
              },
            ],
      ),
    );
  }
  return { kind: 'review', rows, result, plan };
}

export type MemberReviewResolution =
  { kind: 'invalid' } | { kind: 'cancelled' } | { kind: 'resolved'; result: OperationResult };

/** Validate the modal resolution without touching selection, HTTP or the editor. */
export function resolveMemberReview(
  mode: MemberMode,
  result: OperationResult,
  values: ReadonlyMap<string, readonly MergeScalar[]>,
  allowedRoles: readonly string[],
): MemberReviewResolution {
  if (result.kind === 'edit') {
    const tuple = values.get('access');
    const role = tuple?.[0],
      permissions = tuple?.[1],
      active = tuple?.[2];
    if (
      typeof role !== 'string' ||
      typeof permissions !== 'string' ||
      typeof active !== 'boolean' ||
      !allowedRoles.includes(role)
    )
      return { kind: 'invalid' };
    return {
      kind: 'resolved',
      result: {
        ...result,
        change: { rol: role, permisos: permissions.split(',').filter(Boolean), activa: active },
      },
    };
  }
  if (
    result.rows.some(
      (row, index) =>
        !batchStateAlreadyReached(mode, row) && values.get(String(index))?.[0] !== 'confirm',
    )
  )
    return { kind: 'cancelled' };
  return { kind: 'resolved', result };
}
