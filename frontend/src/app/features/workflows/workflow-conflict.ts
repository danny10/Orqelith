import { ApprovalRequest, Rule } from '../../core/api/workflow.contracts';
import { planMerge } from '../../shared/ui/concurrency-merge';

interface RuleFields {
  nombre: string;
  responsableId: string;
  responsableNombre?: string | null;
  segundoResponsableId?: string | null;
  segundoResponsableNombre?: string | null;
  activa: boolean;
}

function configuration(rule: RuleFields) {
  return [rule.responsableId, rule.segundoResponsableId || '', rule.activa] as const;
}

export function ruleDescription(rule: RuleFields): string {
  const first = rule.responsableNombre || 'Nombre no disponible';
  const second = rule.segundoResponsableId
    ? rule.segundoResponsableNombre || 'Nombre no disponible'
    : 'Una etapa';
  return `${first} / ${second} / ${rule.activa ? 'Activa' : 'Inactiva'}`;
}

export function ruleReviewPlan(original: Rule, draft: RuleFields, current: Rule) {
  return planMerge<string>([
    {
      key: 'name',
      label: 'Nombre de la regla',
      original: [original.nombre.trim()],
      draft: [draft.nombre.trim()],
      current: [current.nombre.trim()],
    },
    {
      key: 'configuration',
      label: 'Responsables y estado de la regla',
      original: configuration(original),
      draft: configuration(draft),
      current: configuration(current),
      originalDisplay: ruleDescription(original),
      draftDisplay: ruleDescription(draft),
      currentDisplay: ruleDescription(current),
      requireChoice: true,
    },
  ]);
}

/** A decision must never move to another approval stage or another request. */
export function sameApprovalStage(original: ApprovalRequest, current: ApprovalRequest): boolean {
  return (
    original.id === current.id &&
    original.estado === 'pendiente' &&
    current.estado === 'pendiente' &&
    original.reglaCodigo === current.reglaCodigo &&
    original.reglaVersion === current.reglaVersion &&
    original.solicitanteId === current.solicitanteId &&
    original.responsableId === current.responsableId &&
    (original.siguienteResponsableId ?? null) === (current.siguienteResponsableId ?? null) &&
    (original.primerAprobadorId ?? null) === (current.primerAprobadorId ?? null) &&
    original.titulo === current.titulo &&
    original.motivo === current.motivo
  );
}
