import { UnitContext } from './structure.contracts';
export interface BranchMember {
  usuarioId: string;
  nombre: string;
  rol: string;
  elegible: boolean;
  asignada: boolean;
  version: string | null;
}
export interface BranchAssignmentPage extends UnitContext {
  sucursalId: string;
  sucursal: string;
  sucursalActiva: boolean;
  pagina: number;
  hayMas: boolean;
  tamanoPagina?: number;
  totalRegistros?: number;
  totalPaginas?: number;
  miembros: readonly BranchMember[];
}
export interface UpdateBranchAssignment extends UnitContext {
  version: string | null;
  activa: boolean;
  motivo: string;
}
export function matchesBranchContext(
  value: BranchAssignmentPage,
  org: string,
  ctx: string,
  branch: string,
  page: number,
): boolean {
  return (
    typeof value?.organizacionId === 'string' &&
    typeof value.contextoId === 'string' &&
    typeof value.sucursalId === 'string' &&
    value.organizacionId.toLowerCase() === org.toLowerCase() &&
    value.contextoId.toLowerCase() === ctx.toLowerCase() &&
    value.sucursalId.toLowerCase() === branch.toLowerCase() &&
    value.pagina === page &&
    Array.isArray(value.miembros)
  );
}
export function canChangeAssignment(member: BranchMember, branchActive: boolean): boolean {
  // Revocation always remains possible for persisted active grants, even if the account is no longer eligible.
  return member.asignada || (member.elegible && branchActive);
}
