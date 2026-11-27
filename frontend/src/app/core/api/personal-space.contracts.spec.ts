import { describe, expect, it } from 'vitest';
import { matchesPersonalOwner } from './personal-space.contracts';

describe('personal workspace owner', () => {
  it('accepts the authenticated owner', () =>
    expect(matchesPersonalOwner({ usuarioId: 'ABC', espacio: null }, 'abc')).toBe(true));
  it('rejects another account and an empty owner', () => {
    expect(matchesPersonalOwner({ usuarioId: 'abc', espacio: null }, 'other')).toBe(false);
    expect(matchesPersonalOwner({ usuarioId: '', espacio: null }, '')).toBe(false);
  });
});
