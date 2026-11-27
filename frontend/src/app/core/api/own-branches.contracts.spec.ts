import { describe, expect, it } from 'vitest';
import { matchesOwnBranches, OwnBranchesPage } from './own-branches.contracts';
const page: OwnBranchesPage = {
  organizacionId: 'ORG',
  contextoId: 'CTX',
  pagina: 1,
  hayMas: false,
  sucursales: [{ id: '1', codigo: 'S', nombre: 'Sucursal' }],
};
describe('own branch context', () => {
  it('accepts the current organization, context and page', () =>
    expect(matchesOwnBranches(page, 'org', 'ctx', 1)).toBe(true));
  it('rejects another organization or context', () => {
    expect(matchesOwnBranches(page, 'other', 'ctx', 1)).toBe(false);
    expect(matchesOwnBranches(page, 'org', 'other', 1)).toBe(false);
  });
  it('rejects stale pages and invalid results', () => {
    expect(matchesOwnBranches(page, 'org', 'ctx', 2)).toBe(false);
    expect(
      matchesOwnBranches(
        { ...page, sucursales: Array(26).fill(page.sucursales[0]) },
        'org',
        'ctx',
        1,
      ),
    ).toBe(false);
  });
});
