import type { Observable } from 'rxjs';
import type { WorkflowApi } from '../../core/api/workflow.api';
import type { Rule, ApprovalRequest } from '../../core/api/workflow.contracts';
import type { Draft } from './workflow-draft';

/** Construct the existing request from the validated draft; context checks stay in the component and API. */
export function executeWorkflowDraft(api: Pick<WorkflowApi, 'saveRule' | 'submit' | 'decide'>, d: Draft): Observable<Rule | ApprovalRequest> {
    const common = { organizacionId: d.org, contextoId: d.ctx, motivo: d.motivo.trim() };
    let op: Observable<Rule | ApprovalRequest>;
    if (d.kind === 'rule')
      op = api.saveRule({
        ...common,
        codigo: d.codigo.trim(),
        nombre: d.nombre.trim(),
        responsableId: d.responsableId,
        segundoResponsableId: d.segundoResponsableId || null,
        activa: d.activa,
        version: d.version,
      });
    else if (d.kind === 'request')
      op = api.submit({
        ...common,
        id: d.id,
        reglaCodigo: d.rule.codigo,
        reglaVersion: d.rule.version,
        titulo: d.titulo.trim(),
        ...(d.origin ? { origenSolicitudId: d.origin.id, origenVersion: d.origin.version } : {}),
      });
    else
      op = api.decide(d.row.id, {
        ...common,
        version: d.row.version,
        accion: d.accion,
        responsableId: d.accion === 'reasignar' ? d.responsableId : null,
      });
    return op;
}
