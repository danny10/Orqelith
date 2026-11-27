export interface OwnBranch {
  id: string;
  codigo: string;
  nombre: string;
}
export interface OwnBranchesPage {
  organizacionId: string;
  contextoId: string;
  pagina: number;
  hayMas: boolean;
  tamanoPagina?: number;
  totalRegistros?: number;
  totalPaginas?: number;
  sucursales: readonly OwnBranch[];
}
export function matchesOwnBranches(
  page: OwnBranchesPage,
  org: string,
  ctx: string,
  number: number,
  size = 25,
): boolean {
  return (
    typeof page?.organizacionId === 'string' &&
    typeof page.contextoId === 'string' &&
    page.organizacionId.toLowerCase() === org.toLowerCase() &&
    page.contextoId.toLowerCase() === ctx.toLowerCase() &&
    page.pagina === number &&
    typeof page.hayMas === 'boolean' &&
    Array.isArray(page.sucursales) &&
    page.sucursales.length <= size &&
    page.sucursales.every(
      (b) =>
        !!b &&
        typeof b.id === 'string' &&
        typeof b.codigo === 'string' &&
        typeof b.nombre === 'string',
    )
  );
}
