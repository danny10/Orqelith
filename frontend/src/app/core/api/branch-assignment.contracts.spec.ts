import { describe, expect, it } from 'vitest';
import {
  BranchAssignmentPage,
  BranchMember,
  canChangeAssignment,
  matchesBranchContext,
} from './branch-assignment.contracts';

describe('branch assignments', () => {
  const page: BranchAssignmentPage = {
    organizacionId: 'org',
    contextoId: 'ctx',
    sucursalId: 'branch',
    sucursal: 'Sucursal',
    sucursalActiva: true,
    pagina: 1,
    hayMas: false,
    miembros: [],
  };
  const member: BranchMember = {
    usuarioId: 'user',
    nombre: 'Usuario',
    rol: 'Operador',
    elegible: true,
    asignada: false,
    version: null,
  };
  it('rejects another organization, context, branch or page', () => {
    expect(matchesBranchContext(page, 'ORG', 'CTX', 'BRANCH', 1)).toBe(true);
    expect(matchesBranchContext(page, 'other', 'ctx', 'branch', 1)).toBe(false);
    expect(matchesBranchContext(page, 'org', 'other', 'branch', 1)).toBe(false);
    expect(matchesBranchContext(page, 'org', 'ctx', 'other', 1)).toBe(false);
    expect(matchesBranchContext(page, 'org', 'ctx', 'branch', 2)).toBe(false);
  });
  it('requires eligible membership and active branch for new assignment', () => {
    expect(canChangeAssignment(member, true)).toBe(true);
    expect(canChangeAssignment(member, false)).toBe(false);
    expect(canChangeAssignment({ ...member, elegible: false }, true)).toBe(false);
  });
  it('allows revocation even if member and branch are inactive', () => {
    expect(canChangeAssignment({ ...member, asignada: true, elegible: false }, false)).toBe(true);
  });
});
