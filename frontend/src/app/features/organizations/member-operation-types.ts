import type { ManagedMember, MemberChange } from '../../core/api/organization-management.contracts';

export type BatchMode = 'assign' | 'disable' | 'enable' | 'accountDisable' | 'accountEnable';
export type MemberMode = BatchMode | 'manage' | 'edit';
export interface MemberDialogData {
  mode: MemberMode;
  rows: ManagedMember[];
  global: boolean;
  review?: Exclude<MemberDialogResult, { kind: 'open' }>;
  initial?: Exclude<MemberDialogResult, { kind: 'open' }>;
  conflictDetail?: string;
}
export type MemberDialogResult =
  | { kind: 'batch'; rows: ManagedMember[]; target: string; reason: string; omitted: number }
  | { kind: 'edit'; member: ManagedMember; change: MemberChange }
  | { kind: 'open'; mode: 'edit' | 'disable' | 'enable'; member: ManagedMember };
