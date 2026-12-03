import type { OrganizationManagementApi } from '../../core/api/organization-management.api';
import type {
  ManagedMember,
  MemberSelection,
} from '../../core/api/organization-management.contracts';
import type { MemberMode, MemberDialogResult } from './member-operation-types';

type BatchResult = Extract<MemberDialogResult, { kind: 'batch' }>;
export type MemberBatchCommand =
  | { kind: 'blocked'; clearRejected: boolean }
  | {
      kind: 'account';
      mode: 'accountDisable' | 'accountEnable';
      rows: ManagedMember[];
      active: boolean;
      reason: string;
    }
  | {
      kind: 'membership';
      mode: 'assign' | 'disable' | 'enable';
      selection: MemberSelection[];
      target: string | null;
      active: boolean | null;
      reason: string;
    };

export function buildMemberBatchCommand(
  mode: MemberMode,
  result: BatchResult,
  global: boolean,
): MemberBatchCommand {
  if (mode === 'accountDisable' || mode === 'accountEnable') {
    if (!global) return { kind: 'blocked', clearRejected: true };
    return {
      kind: 'account',
      mode,
      rows: result.rows,
      active: mode === 'accountEnable',
      reason: result.reason,
    };
  }
  if (mode !== 'assign' && mode !== 'disable' && mode !== 'enable')
    return { kind: 'blocked', clearRejected: false };
  return {
    kind: 'membership',
    mode,
    selection: result.rows.map((m) => ({
      organizacionId: m.organizacionId,
      usuarioId: m.usuarioId,
      membresiaVersion: m.membresiaVersion ?? null,
    })),
    target: mode === 'assign' ? result.target : null,
    active: mode === 'assign' ? null : mode === 'enable',
    reason: result.reason,
  };
}

export function executeMemberBatch(
  api: Pick<OrganizationManagementApi, 'accountState' | 'batch'>,
  command: Exclude<MemberBatchCommand, { kind: 'blocked' }>,
) {
  return command.kind === 'account'
    ? api.accountState(command.rows, command.active, command.reason)
    : api.batch(command.selection, command.target, command.active, command.reason);
}
