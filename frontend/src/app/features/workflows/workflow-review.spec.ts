import { describe, expect, it } from 'vitest';
import type { Rule } from '../../core/api/workflow.contracts';
import type { RuleDraft, RequestDraft, State } from './workflow-draft';
import { prepareWorkflowReview } from './workflow-review';

const rule: Rule = {
  codigo: 'A',
  nombre: 'Rule',
  responsableId: 'reviewer',
  activa: true,
  version: 'v1',
};
const current = { ...rule, version: 'v2', nombre: 'Updated rule' };
const state: State = {
  rules: {
    organizacionId: 'org',
    contextoId: 'ctx',
    pagina: 1,
    hayMas: false,
    items: [current],
    admiteSolicitudes: true,
  },
  requests: { organizacionId: 'org', contextoId: 'ctx', pagina: 1, hayMas: false, items: [] },
};
const access = { admin: true, request: true, resolve: true, access: true };
const base = { org: 'org', ctx: 'ctx', key: 'owner', motivo: 'Motivo válido' };
const edit: RuleDraft = {
  ...base,
  kind: 'rule',
  codigo: rule.codigo,
  nombre: rule.nombre,
  responsableId: rule.responsableId,
  responsableNombre: '',
  segundoResponsableId: '',
  segundoResponsableNombre: '',
  activa: true,
  original: rule,
  version: rule.version,
};
const request: RequestDraft = {
  ...base,
  kind: 'request',
  id: 'request',
  rule,
  titulo: 'Solicitud',
  sent: true,
};

describe('Workflow conflict plan', () => {
  it('keeps rule identity, adopts the latest version only for an authorized review', () => {
    const result = prepareWorkflowReview(edit, state, access, 'actor', '');
    expect(result.kind).toBe('review');
    if (result.kind === 'review')
      expect(result.latest).toMatchObject({ version: 'v2', original: current });
    expect(edit.version).toBe('v1');
    expect(prepareWorkflowReview(edit, state, { ...access, admin: false }, 'actor', '').kind).toBe(
      'blocked',
    );
    expect(
      prepareWorkflowReview(
        { ...edit, original: undefined, version: null },
        state,
        access,
        'actor',
        '',
      ).kind,
    ).toBe('blocked');
  });
  it('does not modify an ambiguous idempotent submission', () => {
    expect(prepareWorkflowReview(request, state, access, 'actor', 'Other error').kind).toBe(
      'blocked',
    );
    const result = prepareWorkflowReview(
      request,
      state,
      access,
      'actor',
      'La regla cambió o está inactiva.',
    );
    expect(result.kind).toBe('review');
    if (result.kind === 'review') {
      expect(result.latest).toMatchObject({ id: request.id, rule: current, sent: false });
      expect(result.plan.conflicts).toContain('intent');
    }
    expect(request.sent).toBe(true);
  });
});
