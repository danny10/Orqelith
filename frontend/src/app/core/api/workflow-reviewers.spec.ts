import { describe, expect, it, vi } from 'vitest';
import { firstValueFrom, of } from 'rxjs';
import { collectReviewers } from './workflow-reviewers';
import type { WorkflowPage, Reviewer } from './workflow.contracts';
const page = (n: number, more: boolean, ids: string[], ctx = 'ctx'): WorkflowPage<Reviewer> => ({
  organizacionId: 'org',
  contextoId: ctx,
  pagina: n,
  hayMas: more,
  items: ids.map((usuarioId) => ({ usuarioId, nombre: usuarioId, rol: 'AdministradorEmpresa' })),
});
describe('reviewer catalogue without modal pagination', () => {
  it('loads every page and removes duplicate identities', async () => {
    const load = vi.fn((n: number) =>
      of(n === 1 ? page(1, true, ['a', 'b']) : page(2, false, ['B', 'c'])),
    );
    const result = await firstValueFrom(collectReviewers(load, 'org', 'ctx'));
    expect(result.map((x) => x.usuarioId.toLowerCase())).toEqual(['a', 'b', 'c']);
    expect(load.mock.calls).toEqual([[1], [2]]);
  });
  it('rejects pages from another context rather than exposing partial data', async () => {
    await expect(
      firstValueFrom(
        collectReviewers(
          (n) => of(n === 1 ? page(1, true, ['a']) : page(2, false, ['b'], 'other')),
          'org',
          'ctx',
        ),
      ),
    ).rejects.toThrow();
  });
  it('returns an empty catalogue when there are no eligible reviewers', async () => {
    expect(
      await firstValueFrom(collectReviewers(() => of(page(1, false, [])), 'org', 'ctx')),
    ).toEqual([]);
  });
  it('stops malformed pagination', async () => {
    await expect(
      firstValueFrom(collectReviewers(() => of(page(1, true, [])), 'org', 'ctx')),
    ).rejects.toThrow();
  });
});
