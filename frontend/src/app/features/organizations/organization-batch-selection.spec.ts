import { describe, expect, it } from 'vitest';
import type {
  AdminOrganization,
  OrganizationPage,
} from '../../core/api/organization-management.contracts';
import { reviewOrganizationBatch } from './organization-batch-selection';

const org = (id: string, activa = true, rowVersion = 'v1'): AdminOrganization => ({
  id,
  nombre: id,
  activa,
  rowVersion,
  usuarios: 1,
});
const page = (registros: AdminOrganization[]): OrganizationPage => ({
  pagina: 1,
  totalPaginas: 1,
  totalRegistros: registros.length,
  tamanoPagina: 100,
  registros,
  resumen: {
    total: registros.length,
    activas: registros.filter((x) => x.activa).length,
    inactivas: registros.filter((x) => !x.activa).length,
  },
});
describe('Frozen organization targets', () => {
  it('does not substitute a target', () => {
    expect(
      reviewOrganizationBatch([org('a'), org('b')], page([org('a'), org('c')]), false),
    ).toEqual({ kind: 'incomplete' });
  });
  it('preserves the selected order and excludes already completed states', () => {
    const b = org('b', true, 'v2');
    expect(
      reviewOrganizationBatch([org('a'), org('b')], page([b, org('a', false)]), false),
    ).toEqual({ kind: 'complete', remaining: [b], changed: true });
  });
  it('does not report a change when versions and targets are unchanged', () => {
    const a = org('a');
    expect(reviewOrganizationBatch([a], page([a]), false)).toEqual({
      kind: 'complete',
      remaining: [a],
      changed: false,
    });
  });
});
