import { describe, expect, it } from 'vitest';
import { organizationData } from '../../core/api/organization-management.contracts';
import { resolveMerge } from '../../shared/ui/concurrency-merge';
import { applyOrganizationMerge, organizationMerge } from './organization-merge';

const original = {
  ...organizationData(),
  nombre: 'Original',
  telefono: '1',
  pais: 'CO',
  departamento: 'Atlántico',
  ciudad: 'Barranquilla',
};

describe('Organization field conflict resolution', () => {
  it('retains independent changes, including remote changes to fields not edited locally', () => {
    const current = { ...original, telefono: '2' };
    const plan = organizationMerge(original, { ...original, nombre: 'B' }, current);
    expect(plan.conflicts).toEqual([]);
    expect(applyOrganizationMerge(current, resolveMerge(plan, new Map()))).toEqual({
      ...current,
      nombre: 'B',
    });
  });
  it('asks for an explicit choice and retains unrelated draft edits', () => {
    const current = { ...original, nombre: 'A' };
    const draft = { ...original, nombre: 'B', telefono: '3' };
    const plan = organizationMerge(original, draft, current);
    expect(plan.conflicts).toEqual(['nombre']);
    expect(
      applyOrganizationMerge(current, resolveMerge(plan, new Map([['nombre', 'current']]))),
    ).toEqual({ ...current, telefono: '3' });
    expect(
      applyOrganizationMerge(current, resolveMerge(plan, new Map([['nombre', 'draft']]))),
    ).toEqual(draft);
  });
  it('keeps location and identification groups atomic', () => {
    const current = {
      ...original,
      departamento: 'Antioquia',
      ciudad: 'Medellín',
      tipoIdentificacion: 'NIT',
    };
    const draft = { ...original, ciudad: 'Soledad', numeroIdentificacion: '123' };
    const plan = organizationMerge(original, draft, current);
    expect(plan.conflicts).toEqual(['tipoIdentificacion', 'pais']);
    const result = applyOrganizationMerge(
      current,
      resolveMerge(
        plan,
        new Map([
          ['tipoIdentificacion', 'current'],
          ['pais', 'current'],
        ]),
      ),
    );
    expect(result).toEqual(current);
  });
});
