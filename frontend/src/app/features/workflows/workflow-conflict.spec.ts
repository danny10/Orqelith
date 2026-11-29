import { describe, expect, it } from 'vitest';
import { ApprovalRequest, Rule } from '../../core/api/workflow.contracts';
import { resolveMerge } from '../../shared/ui/concurrency-merge';
import { ruleReviewPlan, sameApprovalStage } from './workflow-conflict';

const rule: Rule = {
  codigo: 'rule',
  nombre: 'Regla',
  responsableId: 'internal-a',
  responsableNombre: 'Ana',
  segundoResponsableId: null,
  activa: true,
  version: 'v1',
};
const request: ApprovalRequest = {
  id: 'request',
  reglaCodigo: rule.codigo,
  reglaVersion: rule.version,
  reglaNombre: rule.nombre,
  titulo: 'Solicitud',
  motivo: 'Motivo',
  motivoResolucion: null,
  solicitanteId: 'actor',
  responsableId: 'internal-a',
  siguienteResponsableId: 'internal-b',
  estado: 'pendiente',
  version: 'v1',
  creadaUtc: '2026-11-28T00:00:00Z',
  resueltaUtc: null,
  resueltaPor: null,
};

describe('Workflow conflict recovery', () => {
  it('keeps independent text and asks for explicit reviewer and state selection', () => {
    const draft = { ...rule, nombre: 'Mi regla', activa: false };
    const current = {
      ...rule,
      version: 'v2',
      responsableId: 'internal-b',
      responsableNombre: 'Beatriz',
    };
    const plan = ruleReviewPlan(rule, draft, current);
    expect(plan.conflicts).toEqual(['configuration']);
    const resolved = resolveMerge(plan, new Map([['configuration', 'current']]));
    expect(resolved.get('name')).toEqual(['Mi regla']);
    expect(resolved.get('configuration')).toEqual(['internal-b', '', true]);
    expect(plan.groups[1].currentDisplay).toContain('Beatriz');
    expect(plan.groups[1].currentDisplay).not.toContain('internal-b');
  });
  it('does not adopt the next approval stage', () => {
    expect(
      sameApprovalStage(request, {
        ...request,
        responsableId: 'internal-b',
        siguienteResponsableId: null,
        primerAprobadorId: 'internal-a',
        version: 'v2',
      }),
    ).toBe(false);
  });
  it('does not adopt a closed or substituted request', () => {
    expect(sameApprovalStage(request, { ...request, estado: 'aprobada' })).toBe(false);
    expect(sameApprovalStage(request, { ...request, id: 'other' })).toBe(false);
    expect(sameApprovalStage(request, { ...request, titulo: 'Otro título' })).toBe(false);
    expect(sameApprovalStage(request, { ...request, motivo: 'Otro motivo' })).toBe(false);
  });
  it('recognizes the same pending stage without requiring an equal version', () => {
    expect(sameApprovalStage(request, { ...request, version: 'v2' })).toBe(true);
  });
});
