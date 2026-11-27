import type { AuthTokens } from './contracts';
export interface Rule {
  codigo: string;
  nombre: string;
  responsableId: string;
  responsableNombre?: string | null;
  segundoResponsableId?: string | null;
  segundoResponsableNombre?: string | null;
  activa: boolean;
  version: string;
}
export interface Reviewer {
  usuarioId: string;
  nombre: string;
  rol: string;
}
export type RequestState = 'pendiente' | 'aprobada' | 'rechazada' | 'cancelada';
export type Decision = 'aprobar' | 'rechazar' | 'cancelar' | 'reasignar';
export interface ApprovalRequest {
  id: string;
  reglaCodigo: string;
  reglaVersion: string;
  reglaNombre: string;
  titulo: string;
  motivo: string;
  motivoResolucion: string | null;
  solicitanteId: string;
  responsableId: string;
  solicitanteNombre?: string | null;
  responsableNombre?: string | null;
  siguienteResponsableId?: string | null;
  primerAprobadorId?: string | null;
  estado: RequestState;
  version: string;
  creadaUtc: string;
  resueltaUtc: string | null;
  resueltaPor: string | null;
}
export interface WorkflowPage<T> {
  organizacionId: string;
  contextoId: string;
  pagina: number;
  hayMas: boolean;
  tamanoPagina?: number;
  totalRegistros?: number;
  totalPaginas?: number;
  items: readonly T[];
  admiteSolicitudes?: boolean | null;
}
export interface WorkflowContext {
  organizacionId: string;
  contextoId: string;
}
export interface SaveRule extends WorkflowContext {
  codigo: string;
  nombre: string;
  responsableId: string;
  segundoResponsableId?: string | null;
  activa: boolean;
  version: string | null;
  motivo: string;
}
export interface SubmitRequest extends WorkflowContext {
  id: string;
  reglaCodigo: string;
  reglaVersion: string;
  titulo: string;
  motivo: string;
  origenSolicitudId?: string;
  origenVersion?: string;
}
export interface ResolveRequest extends WorkflowContext {
  version: string;
  accion: Decision;
  motivo: string;
  responsableId: string | null;
}
export function sameId(a: string | null | undefined, b: string | null | undefined): boolean {
  return (
    typeof a === 'string' &&
    typeof b === 'string' &&
    a.length > 0 &&
    b.length > 0 &&
    a.toLowerCase() === b.toLowerCase()
  );
}
export function matchesWorkflowPage<T>(
  page: WorkflowPage<T>,
  org: string,
  ctx: string,
  n: number,
): boolean {
  return (
    sameId(page?.organizacionId, org) &&
    sameId(page?.contextoId, ctx) &&
    page?.pagina === n &&
    Array.isArray(page?.items)
  );
}
export function admitsWorkflowRequests(page: WorkflowPage<Rule> | null | undefined): boolean {
  return page?.admiteSolicitudes === true;
}
// Presentation only: the server always validates JWT, context, membership and operation.
export function workflowAccess(tokens: AuthTokens | null): {
  admin: boolean;
  request: boolean;
  resolve: boolean;
  access: boolean;
} {
  const none = { admin: false, request: false, resolve: false, access: false };
  if (
    !tokens ||
    !tokens.organizationId ||
    !tokens.contextId ||
    tokens.cuentaPersonal ||
    tokens.cambioContrasenaPendiente
  )
    return none;
  try {
    const payload = tokens.accessToken.split('.')[1]?.replace(/-/g, '+').replace(/_/g, '/');
    if (!payload) return none;
    const data: unknown = JSON.parse(atob(payload.padEnd(Math.ceil(payload.length / 4) * 4, '=')));
    if (typeof data !== 'object' || data === null || !('orq_permission' in data)) return none;
    const raw = data.orq_permission;
    const permissions = Array.isArray(raw) ? raw : typeof raw === 'string' ? [raw] : [];
    const admin =
      (tokens.roles.includes('AdministradorEmpresa') ||
        tokens.roles.includes('AdministradorGlobal')) &&
      permissions.includes('usuarios.manage');
    const request = admin || permissions.includes('flujos.solicitar');
    const resolve = admin || permissions.includes('flujos.resolver');
    return { admin, request, resolve, access: request || resolve };
  } catch {
    return none;
  }
}
export function validReviewers(first: string, second: string | null | undefined): boolean {
  return !!first && (!second || !sameId(first, second));
}
export function canRequestRule(rule: Rule, actor: string | null | undefined): boolean {
  return (
    !!actor &&
    rule.activa &&
    !sameId(rule.responsableId, actor) &&
    !sameId(rule.segundoResponsableId, actor)
  );
}
export function canReassignReviewer(row: ApprovalRequest, next: string): boolean {
  return (
    !!next &&
    ![row.solicitanteId, row.responsableId, row.siguienteResponsableId, row.primerAprobadorId].some(
      (id) => sameId(id, next),
    )
  );
}
export function allowedDecisions(
  row: ApprovalRequest,
  actor: string,
  access: ReturnType<typeof workflowAccess>,
): Decision[] {
  if (row.estado !== 'pendiente') return [];
  const result: Decision[] = [];
  const owner = sameId(row.solicitanteId, actor);
  if (access.resolve && !owner && sameId(row.responsableId, actor))
    result.push('aprobar', 'rechazar');
  if (access.admin || (access.request && owner)) result.push('cancelar');
  if (access.admin) result.push('reasignar');
  return result;
}

/** Reissue starts a new approval cycle; no historical decision is changed. */
export function canReissue(row: ApprovalRequest, actor: string | null | undefined): boolean {
  return (
    sameId(row.solicitanteId, actor) && (row.estado === 'cancelada' || row.estado === 'rechazada')
  );
}
