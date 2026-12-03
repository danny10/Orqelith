import { Roles } from '../../core/auth/roles';
import {
  ApprovalRequest,
  Decision,
  Reviewer,
  Rule,
  WorkflowPage,
  sameId,
  validReviewers,
  canReissue,
  allowedDecisions,
  canReassignReviewer,
  workflowAccess,
} from '../../core/api/workflow.contracts';

export type DraftBase = { org: string; ctx: string; motivo: string; key: string };
export type RuleDraft = DraftBase & {
  kind: 'rule';
  codigo: string;
  nombre: string;
  responsableId: string;
  responsableNombre: string;
  segundoResponsableId: string;
  segundoResponsableNombre: string;
  activa: boolean;
  version: string | null;
  original?: Rule;
};
export type RequestDraft = DraftBase & {
  kind: 'request';
  id: string;
  rule: Rule;
  titulo: string;
  origin?: ApprovalRequest;
  sent?: boolean;
};
export type DecisionDraft = DraftBase & {
  kind: 'decision';
  row: ApprovalRequest;
  accion: Decision;
  responsableId: string;
};
export type Draft = RuleDraft | RequestDraft | DecisionDraft;
export type State = { rules: WorkflowPage<Rule>; requests: WorkflowPage<ApprovalRequest> };

export function validWorkflowDraft(
  d: Draft,
  state: State | null | undefined,
  access: ReturnType<typeof workflowAccess>,
  actor: string | undefined,
  canSubmit: (rule: Rule) => boolean,
): boolean {
  if (d.motivo.trim().length < 5 || d.motivo.length > 500) return false;
  if (d.kind === 'rule')
    return (
      !!state &&
      (!d.version ||
        !!state?.rules.items.some((r) => r.codigo === d.codigo && r.version === d.version)) &&
      access.admin &&
      /^[A-Za-z0-9][A-Za-z0-9_-]{0,39}$/.test(d.codigo.trim()) &&
      d.nombre.trim().length > 0 &&
      d.nombre.length <= 180 &&
      validReviewers(d.responsableId, d.segundoResponsableId)
    );
  if (d.kind === 'request' && d.sent)
    return access.request && d.titulo.trim().length > 0 && d.titulo.length <= 180;
  if (d.kind === 'request')
    return (
      !!state?.rules.items.some(
        (r) => r.codigo === d.rule.codigo && r.version === d.rule.version,
      ) &&
      canSubmit(d.rule) &&
      (!d.origin ||
        !!state?.requests.items.some(
          (row) =>
            sameId(row.id, d.origin?.id) &&
            row.version === d.origin?.version &&
            canReissue(row, actor),
        )) &&
      d.titulo.trim().length > 0 &&
      d.titulo.length <= 180
    );
  return (
    !!state?.requests.items.find(
      (row) => sameId(row.id, d.row.id) && row.version === d.row.version,
    ) &&
    allowedDecisions(d.row, actor ?? '', access).includes(d.accion) &&
    (d.accion !== 'reasignar' || canReassignReviewer(d.row, d.responsableId))
  );
}

export function buildReviewerOptions(
  reviewers: readonly Reviewer[],
  selected: string,
  label: string | null | undefined,
  excluded = '',
): { value: string; label: string }[] {
  const options = reviewers
    .filter((p) => !sameId(p.usuarioId, excluded))
    .map((p) => ({
      value: p.usuarioId,
      label: `${p.nombre} · ${p.rol === Roles.companyAdmin ? 'Administrador Empresa' : p.rol}`,
    }));
  if (selected && !options.some((o) => sameId(o.value, selected)) && !sameId(selected, excluded))
    options.unshift({ value: selected, label: label || 'Selección actual' });
  return options;
}

export function updateDraftReviewer(
  draft: Draft | null,
  reviewers: readonly Reviewer[],
  field: 'responsableId' | 'segundoResponsableId',
  id: string,
): Draft | null {
  if (!draft || draft.kind === 'request') return draft;
  if (draft.kind === 'decision')
    return field === 'responsableId' ? { ...draft, responsableId: id } : draft;
  const label = reviewers.find((p) => sameId(p.usuarioId, id))?.nombre ?? '';
  return field === 'responsableId'
    ? {
        ...draft,
        responsableId: id,
        responsableNombre: label,
        ...(sameId(id, draft.segundoResponsableId)
          ? { segundoResponsableId: '', segundoResponsableNombre: '' }
          : {}),
      }
    : { ...draft, segundoResponsableId: id, segundoResponsableNombre: label };
}
