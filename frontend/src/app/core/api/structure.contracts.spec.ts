import { describe, expect, it } from 'vitest';
import { matchesUnitContext, UnitsPage } from './structure.contracts';

describe('structure context', () => {
  const page: UnitsPage = {
    organizacionId: 'org-a',
    contextoId: 'ctx-a',
    pagina: 1,
    hayMas: false,
    unidades: [],
  };
  it('accepts only the active organization and context', () => {
    expect(matchesUnitContext(page, 'ORG-A', 'CTX-A')).toBe(true);
    expect(matchesUnitContext(page, 'org-b', 'ctx-a')).toBe(false);
    expect(matchesUnitContext(page, 'org-a', 'ctx-b')).toBe(false);
  });
});
