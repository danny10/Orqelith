import type { ManagedMember } from './organization-management.contracts';

/** Preserve the exact selected account IDs and fail closed on inconsistent version stamps. */
export function accountStateSelection(
  rows: readonly Pick<ManagedMember, 'usuarioId' | 'version'>[],
) {
  const versions = new Map<string, string | null>();
  for (const row of rows) {
    const stamp = row.version ?? null;
    if (!versions.has(row.usuarioId)) versions.set(row.usuarioId, stamp);
    else if (versions.get(row.usuarioId) !== stamp) versions.set(row.usuarioId, null);
  }
  return { usuarios: [...versions.keys()], versiones: Object.fromEntries(versions) };
}
