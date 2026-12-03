import { Roles } from '../../core/auth/roles';
import type { ManagedMember } from '../../core/api/organization-management.contracts';

export const memberKey = (m: ManagedMember) => `${m.organizacionId}:${m.usuarioId}`;
export const membershipsOf = (m: ManagedMember): ManagedMember[] =>
  m.membresias?.length ? m.membresias : [m];

export const memberRoleName = (role: string): string =>
  role === Roles.companyAdmin ? 'Administrador Empresa' : role;

export function memberRoleOptions(global: boolean): { value: string; label: string }[] {
  return [
    { value: Roles.operator, label: 'Operador' },
    ...(global
      ? [
          { value: Roles.consultation, label: 'Consulta' },
          { value: Roles.companyAdmin, label: 'Administrador Empresa' },
        ]
      : []),
  ];
}
