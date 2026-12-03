import { ManagedMember, MemberChange } from '../../core/api/organization-management.contracts';
import { newPersonal, normalizePersonal, PersonalData } from '../../core/api/personal-data';
import { MergeScalar, planMerge } from '../../shared/ui/concurrency-merge';
import { memberKey } from './member-selection';

export function accountFields(member: ManagedMember): PersonalData {
  const data = newPersonal(member.datosPersonales ?? null);
  data.telefono = member.telefono ?? data.telefono;
  return data;
}

const personalGroups: readonly {
  key: string;
  label: string;
  fields: readonly (keyof PersonalData)[];
}[] = [
  { key: 'firstName', label: 'Primer nombre', fields: ['primerNombre'] },
  { key: 'middleName', label: 'Segundo nombre', fields: ['segundoNombre'] },
  { key: 'lastName', label: 'Primer apellido', fields: ['primerApellido'] },
  { key: 'secondLastName', label: 'Segundo apellido', fields: ['segundoApellido'] },
  {
    key: 'document',
    label: 'Documento de identidad',
    fields: ['paisDocumento', 'tipoDocumento', 'numeroDocumento'],
  },
  { key: 'sex', label: 'Sexo', fields: ['sexo'] },
  { key: 'birthDate', label: 'Fecha de nacimiento', fields: ['fechaNacimiento'] },
  { key: 'phone', label: 'Teléfono', fields: ['telefono'] },
  {
    key: 'residence',
    label: 'Ubicación de residencia',
    fields: ['paisResidencia', 'departamento', 'ciudad'],
  },
  { key: 'address', label: 'Dirección', fields: ['direccion'] },
];

export function accountReviewPlan(
  original: PersonalData,
  draft: PersonalData,
  current: PersonalData,
) {
  const o = normalizePersonal(original),
    d = normalizePersonal(draft),
    c = normalizePersonal(current);
  return planMerge<string>(
    personalGroups.map((group) => ({
      key: group.key,
      label: group.label,
      original: group.fields.map((field) => o[field]),
      draft: group.fields.map((field) => d[field]),
      current: group.fields.map((field) => c[field]),
    })),
  );
}

export function reviewedAccount(
  current: PersonalData,
  values: ReadonlyMap<string, readonly MergeScalar[]>,
): PersonalData | null {
  const result = { ...current };
  for (const group of personalGroups) {
    const tuple = values.get(group.key);
    if (!tuple || tuple.length !== group.fields.length) return null;
    for (let index = 0; index < group.fields.length; index++) {
      const value = tuple[index];
      if (value !== null && typeof value !== 'string') return null;
      result[group.fields[index]] = value;
    }
  }
  return result;
}

export function membershipChange(member: ManagedMember): MemberChange {
  return {
    rol: member.rol,
    permisos: member.permisos.split(',').filter(Boolean),
    activa: member.activa,
  };
}

function accessTuple(change: MemberChange) {
  return [change.rol, [...new Set(change.permisos)].sort().join(','), change.activa] as const;
}

export function memberAccessPlan(
  original: ManagedMember,
  draft: MemberChange,
  current: ManagedMember,
  describe: (change: MemberChange) => string,
) {
  const before = membershipChange(original),
    now = membershipChange(current);
  return planMerge<string>([
    {
      key: 'access',
      label: 'Rol, permisos y estado de la membresía',
      original: accessTuple(before),
      draft: accessTuple(draft),
      current: accessTuple(now),
      originalDisplay: describe(before),
      draftDisplay: describe(draft),
      currentDisplay: describe(now),
      requireChoice: true,
    },
  ]);
}

/** Preserve the exact original selection. Do not silently omit or substitute records. */
export function sameMemberIdentity(original: ManagedMember, current: ManagedMember): boolean {
  return (
    original.usuarioId === current.usuarioId && original.organizacionId === current.organizacionId
  );
}

export function refreshMemberSelection(
  original: readonly ManagedMember[],
  available: readonly ManagedMember[],
  accountMode: boolean,
): ManagedMember[] | null {
  const identity = (member: ManagedMember) => (accountMode ? member.usuarioId : memberKey(member));
  const selected = new Set(original.map(identity));
  if (!original.length || selected.size !== original.length) return null;
  // A duplicate is ambiguous even when both rows have the same version.
  const indexed = new Map<string, ManagedMember | null>();
  for (const row of available) {
    const key = identity(row);
    if (selected.has(key)) indexed.set(key, indexed.has(key) ? null : row);
  }
  const result: ManagedMember[] = [];
  for (const row of original) {
    const match = indexed.get(identity(row));
    if (!match) return null;
    result.push(match);
  }
  return result;
}

/** A no-op is safe to acknowledge only for the exact authorized resource and intended state. */
export function batchStateAlreadyReached(mode: string, row: ManagedMember): boolean {
  switch (mode) {
    case 'disable':
      return !row.activa;
    case 'enable':
      return row.activa;
    case 'accountDisable':
      return !row.usuarioActivo && row.suspendidoPorOrganizacion !== true;
    case 'accountEnable':
      return row.usuarioActivo;
    default:
      return false;
  }
}

/** Use only an exact, uniquely identified account with an authorized editable projection. */
export function findEditableAccount(
  original: ManagedMember,
  available: readonly ManagedMember[],
): ManagedMember | null {
  const matches = available.filter((row) => sameMemberIdentity(original, row));
  if (matches.length !== 1) return null;
  const latest = matches[0];
  return latest.version && latest.datosPersonales ? latest : null;
}
