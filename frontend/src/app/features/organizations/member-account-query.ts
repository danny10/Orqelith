import { map, Observable } from 'rxjs';
import { OrganizationManagementApi } from '../../core/api/organization-management.api';
import { ManagedMember } from '../../core/api/organization-management.contracts';
import { findEditableAccount } from './member-conflict';

export function loadEditableMemberAccount(
  api: OrganizationManagementApi,
  member: ManagedMember,
  canManage: (member: ManagedMember) => boolean,
): Observable<ManagedMember | null> {
  return api
    .managedMembers(
      1,
      {
        organizacionId: member.organizacionId,
        busqueda: member.email ?? undefined,
        agruparUsuarios: false,
      },
      100,
    )
    .pipe(
      map((data) => {
        const latest = findEditableAccount(member, data.registros);
        return latest && canManage(latest) ? latest : null;
      }),
    );
}
