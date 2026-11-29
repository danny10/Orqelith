import {
  OrganizationData,
  ORGANIZATION_SECTIONS,
  normalizeOrganizationData,
} from '../../core/api/organization-management.contracts';
import { MergeGroup, MergeScalar, planMerge } from '../../shared/ui/concurrency-merge';

type Key = keyof OrganizationData;
const atomic: readonly { key: Key; label: string; fields: readonly Key[] }[] = [
  {
    key: 'tipoIdentificacion',
    label: 'Tipo y número de identificación',
    fields: ['tipoIdentificacion', 'numeroIdentificacion'],
  },
  { key: 'pais', label: 'País, departamento y ciudad', fields: ['pais', 'departamento', 'ciudad'] },
];
const fields = ORGANIZATION_SECTIONS.flatMap((section) => section.fields);
const groups = [
  ...atomic,
  ...fields
    .filter((field) => !atomic.some((group) => group.fields.includes(field.key)))
    .map((field) => ({ key: field.key, label: field.label, fields: [field.key] })),
];

export function organizationMerge(
  original: OrganizationData,
  draft: OrganizationData,
  current: OrganizationData,
) {
  const sources = [original, draft, current].map(normalizeOrganizationData);
  return planMerge(
    groups.map((group): MergeGroup<string> => ({
      key: group.key,
      label: group.label,
      original: group.fields.map((field) => sources[0][field]),
      draft: group.fields.map((field) => sources[1][field]),
      current: group.fields.map((field) => sources[2][field]),
    })),
  );
}

export function applyOrganizationMerge(
  current: OrganizationData,
  values: ReadonlyMap<string, readonly MergeScalar[]>,
): OrganizationData {
  const result = { ...current };
  for (const group of groups) {
    const selected = values.get(group.key);
    if (!selected || selected.length !== group.fields.length)
      throw new Error('Incomplete organization merge.');
    group.fields.forEach((field, index) => {
      const value = selected[index];
      if (value !== null && typeof value !== 'string')
        throw new Error('Invalid organization field.');
      if (field === 'nombre') result.nombre = value ?? '';
      else result[field] = value;
    });
  }
  return result;
}
