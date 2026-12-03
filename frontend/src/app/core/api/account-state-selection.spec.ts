import { describe, expect, it } from 'vitest';
import { accountStateSelection } from './account-state-selection';

describe('Account state selection', () => {
  it('preserves insertion order, deduplicates and rejects inconsistent account stamps', () => {
    expect(
      accountStateSelection([
        { usuarioId: 'b', version: 'v1' },
        { usuarioId: 'a', version: 'v2' },
        { usuarioId: 'b', version: 'v3' },
        { usuarioId: 'b', version: 'v1' },
        { usuarioId: 'c' },
        { usuarioId: 'c', version: null },
      ]),
    ).toEqual({ usuarios: ['b', 'a', 'c'], versiones: { b: null, a: 'v2', c: null } });
  });
  it('preserves identical stamps and handles an empty selection', () => {
    expect(
      accountStateSelection([
        { usuarioId: 'a', version: 'v' },
        { usuarioId: 'a', version: 'v' },
      ]),
    ).toEqual({ usuarios: ['a'], versiones: { a: 'v' } });
    expect(accountStateSelection([])).toEqual({ usuarios: [], versiones: {} });
  });
});
