import type { MemberChange } from '../../core/api/organization-management.contracts';
import { PERMISSION_GROUPS } from '../../shared/ui/permission-groups';
import { memberRoleName } from './member-selection';

export function describeMemberAccess(change: MemberChange): string {
  const remaining = new Set(change.permisos);
  const groups = PERMISSION_GROUPS.flatMap((group) => {
    const labels = group.items
      .filter((item) => remaining.delete(item.key))
      .map((item) => item.label);
    return labels.length ? [`${group.name}: ${labels.join(', ')}`] : [];
  });
  if (remaining.size) groups.push(`Permisos no identificados: ${remaining.size}`);
  return [
    `${memberRoleName(change.rol)} · ${change.activa ? 'Activa' : 'Inactiva'}`,
    ...(groups.length ? groups : ['Sin permisos específicos']),
  ].join('\n');
}
