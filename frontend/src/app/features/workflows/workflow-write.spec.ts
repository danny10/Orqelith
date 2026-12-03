import { of } from 'rxjs';
import { describe, expect, it, vi } from 'vitest';
import type { Rule, ApprovalRequest } from '../../core/api/workflow.contracts';
import { executeWorkflowDraft } from './workflow-write';
const rule: Rule = { codigo: 'R', nombre: 'Rule', responsableId: 'r', activa: true, version: 'v1' };
const api = () => ({
  saveRule: vi.fn(() => of(rule)),
  submit: vi.fn(() => of({} as ApprovalRequest)),
  decide: vi.fn(() => of({} as ApprovalRequest)),
});
describe('Workflow write mapping', () => {
  it('preserves organization, context and concurrency version when saving a rule', () => {
    const a = api();
    executeWorkflowDraft(a, {
      kind: 'rule',
      org: 'org',
      ctx: 'ctx',
      motivo: ' reason ',
      key: 'key',
      codigo: ' R ',
      nombre: ' Rule ',
      responsableId: 'r',
      responsableNombre: 'Reviewer',
      segundoResponsableId: '',
      segundoResponsableNombre: '',
      activa: true,
      version: 'v1',
    }).subscribe();
    expect(a.saveRule).toHaveBeenCalledWith({
      organizacionId: 'org',
      contextoId: 'ctx',
      motivo: 'reason',
      codigo: 'R',
      nombre: 'Rule',
      responsableId: 'r',
      segundoResponsableId: null,
      activa: true,
      version: 'v1',
    });
    expect(a.submit).not.toHaveBeenCalled();
    expect(a.decide).not.toHaveBeenCalled();
  });
});
