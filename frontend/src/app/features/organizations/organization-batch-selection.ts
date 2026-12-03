import type {
  AdminOrganization,
  OrganizationPage,
} from '../../core/api/organization-management.contracts';

export type OrganizationBatchReview =
  { kind: 'incomplete' } | { kind: 'complete'; remaining: AdminOrganization[]; changed: boolean };

/** Reconcile only the original targets, in their original order. Never add a new organization. */
export function reviewOrganizationBatch(
  rows: readonly AdminOrganization[],
  page: OrganizationPage,
  activa: boolean,
): OrganizationBatchReview {
  const current = new Map(page.registros.map((row) => [row.id, row]));
  const complete =
    page.pagina === 1 &&
    page.totalRegistros === rows.length &&
    page.registros.length === rows.length &&
    rows.every((row) => !!current.get(row.id)?.rowVersion);
  if (!complete) return { kind: 'incomplete' };
  const versions = new Map(rows.map((row) => [row.id, row.rowVersion]));
  const remaining = rows
    .map((row) => current.get(row.id))
    .filter((row): row is AdminOrganization => !!row && row.activa !== activa);
  const changed =
    remaining.length !== rows.length ||
    remaining.some((row) => versions.get(row.id) !== row.rowVersion);
  return { kind: 'complete', remaining, changed };
}
