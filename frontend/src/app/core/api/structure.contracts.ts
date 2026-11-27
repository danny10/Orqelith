export type UnitType = 'sucursal' | 'departamento' | 'centro-costo';
export interface Unit {
  id: string;
  tipo: UnitType;
  codigo: string;
  nombre: string;
  activa: boolean;
  version: string;
}
export interface UnitsPage {
  organizacionId: string;
  contextoId: string;
  pagina: number;
  hayMas: boolean;
  tamanoPagina?: number;
  totalRegistros?: number;
  totalPaginas?: number;
  unidades: readonly Unit[];
}
export interface UnitContext {
  organizacionId: string;
  contextoId: string;
}
export interface CreateUnit extends UnitContext {
  tipo: UnitType;
  codigo: string;
  nombre: string;
  motivo: string;
}
export interface UpdateUnit extends UnitContext {
  version: string;
  nombre: string;
  activa: boolean;
  motivo: string;
}
export function matchesUnitContext(page: UnitsPage, org: string, ctx: string): boolean {
  return (
    typeof page?.organizacionId === 'string' &&
    typeof page.contextoId === 'string' &&
    page.organizacionId.toLowerCase() === org.toLowerCase() &&
    page.contextoId.toLowerCase() === ctx.toLowerCase()
  );
}
