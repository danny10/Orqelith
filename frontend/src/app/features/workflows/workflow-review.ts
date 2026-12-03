import {
  admitsWorkflowRequests,
  allowedDecisions,
  canReassignReviewer,
  canRequestRule,
  canReissue,
  sameId,
  workflowAccess,
} from '../../core/api/workflow.contracts';
import { MergePlan, planMerge } from '../../shared/ui/concurrency-merge';
import { Draft, State } from './workflow-draft';
import { ruleDescription, ruleReviewPlan, sameApprovalStage } from './workflow-conflict';

type WorkflowReview =
  { kind: 'blocked'; message: string } | { kind: 'review'; latest: Draft; plan: MergePlan<string> };

/** Prepare a conflict review; no writes, dialogs, or changes to the original draft. */
export function prepareWorkflowReview(
  d: Draft,
  data: State,
  access: ReturnType<typeof workflowAccess>,
  actor: string | undefined,
  rejectedDetail: string,
): WorkflowReview {
  const fail = (message: string): WorkflowReview => ({ kind: 'blocked', message });
  let latest: Draft;
  let plan: MergePlan<string>;
  if (d.kind === 'rule') {
    const current = data.rules.items.find((rule) => rule.codigo === d.original?.codigo);
    if (!d.original || !d.version || !current?.version || !access.admin)
      return fail(
        'No se recuperó la misma regla autorizada. El borrador permanece bloqueado. Una alta no se convierte en una edición.',
      );
    latest = { ...d, version: current.version, original: current };
    plan = ruleReviewPlan(d.original, d, current);
  } else if (d.kind === 'decision') {
    const current = data.requests.items.find((row) => sameId(row.id, d.row.id));
    if (
      !current?.version ||
      !sameApprovalStage(d.row, current) ||
      !allowedDecisions(current, actor ?? '', access).includes(d.accion) ||
      (d.accion === 'reasignar' && !canReassignReviewer(current, d.responsableId))
    )
      return fail(
        'La solicitud cambió de etapa, estado o responsable, o la acción dejó de estar autorizada. No se reenviará la decisión.',
      );
    latest = { ...d, row: current };
    plan = planMerge<string>([
      {
        key: 'intent',
        label: 'Decisión sobre la solicitud',
        original: ['Pendiente'],
        draft: [d.accion],
        current: ['Pendiente'],
        requireChoice: true,
      },
    ]);
  } else {
    // Do not change an idempotency payload after an ambiguous failure or a conflicting identifier.
    if (rejectedDetail !== 'La regla cambió o está inactiva.')
      return fail(
        'No es seguro modificar el envío rechazado. Conserva el título y el motivo para revisarlos; no se generará otra solicitud automáticamente.',
      );
    const current = data.rules.items.find((rule) => rule.codigo === d.rule.codigo);
    if (
      !current?.version ||
      !admitsWorkflowRequests(data.rules) ||
      !access.request ||
      !canRequestRule(current, actor) ||
      data.requests.items.some((row) => sameId(row.id, d.id))
    )
      return fail(
        'No se pudo verificar que la misma regla admita la solicitud. El borrador se conserva.',
      );
    if (
      d.origin &&
      !data.requests.items.some(
        (row) =>
          sameId(row.id, d.origin?.id) &&
          row.version === d.origin?.version &&
          canReissue(row, actor),
      )
    )
      return fail('La solicitud de origen cambió o no admite una nueva emisión.');
    latest = { ...d, rule: current, sent: false };
    plan = planMerge<string>([
      {
        key: 'intent',
        label: 'Regla y responsables de la solicitud',
        original: ['previous'],
        draft: ['confirm'],
        current: ['current'],
        originalDisplay: `${d.rule.nombre}: ${ruleDescription(d.rule)}`,
        draftDisplay: `Radicar con la regla actual: ${current.nombre}: ${ruleDescription(current)}`,
        currentDisplay: 'No radicar la solicitud',
        requireChoice: true,
      },
    ]);
  }
  return { kind: 'review', latest, plan };
}
