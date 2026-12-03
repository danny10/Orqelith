import { describe, expect, it } from 'vitest';
import type { Rule } from '../../core/api/workflow.contracts';
import {
  RuleDraft,
  RequestDraft,
  State,
  validWorkflowDraft,
  buildReviewerOptions,
  updateDraftReviewer,
} from './workflow-draft';
const access = { admin: true, request: true, resolve: true, access: true };
const rule: Rule = {
  codigo: 'A1',
  nombre: 'Regla',
  responsableId: 'reviewer',
  activa: true,
  version: 'v1',
};
const state: State = {
  rules: { organizacionId: 'org', contextoId: 'ctx', pagina: 1, hayMas: false, items: [rule] },
  requests: { organizacionId: 'org', contextoId: 'ctx', pagina: 1, hayMas: false, items: [] },
};
const draft: RuleDraft = {
  org: 'org',
  ctx: 'ctx',
  key: 'owner',
  motivo: 'Motivo válido',
  kind: 'rule',
  codigo: rule.codigo,
  nombre: rule.nombre,
  responsableId: rule.responsableId,
  responsableNombre: '',
  segundoResponsableId: '',
  segundoResponsableNombre: '',
  activa: true,
  version: rule.version,
};
describe('Workflow draft validation', () => {
  it('requires the current version, administrative admission and separate reviewers', () => {
    expect(validWorkflowDraft(draft, state, access, 'actor', () => true)).toBe(true);
    expect(
      validWorkflowDraft({ ...draft, version: 'old' }, state, access, 'actor', () => true),
    ).toBe(false);
    expect(validWorkflowDraft(draft, state, { ...access, admin: false }, 'actor', () => true)).toBe(
      false,
    );
    expect(
      validWorkflowDraft(
        { ...draft, segundoResponsableId: 'REVIEWER' },
        state,
        access,
        'actor',
        () => true,
      ),
    ).toBe(false);
  });
  it('preserves the sent draft retry semantics without removing reason or permission checks', () => {
    const request: RequestDraft = {
      org: 'org',
      ctx: 'ctx',
      key: 'owner',
      motivo: 'Motivo válido',
      kind: 'request',
      id: 'request',
      rule,
      titulo: 'Solicitud',
      sent: true,
    };
    expect(validWorkflowDraft(request, null, access, 'actor', () => false)).toBe(true);
    expect(
      validWorkflowDraft({ ...request, motivo: 'x' }, null, access, 'actor', () => false),
    ).toBe(false);
    expect(
      validWorkflowDraft(request, null, { ...access, request: false }, 'actor', () => true),
    ).toBe(false);
  });
});

describe('Reviewer selection', () => {
  const reviewers = [
    { usuarioId: 'one', nombre: 'One', rol: 'Operador' },
    { usuarioId: 'two', nombre: 'Two', rol: 'Operador' },
  ];
  it('retains a selected historical reviewer but excludes the other reviewer case-insensitively', () => {
    expect(buildReviewerOptions(reviewers, 'old', 'Historical', 'TWO')).toEqual([
      { value: 'old', label: 'Historical' },
      { value: 'one', label: 'One · Operador' },
    ]);
    expect(buildReviewerOptions(reviewers, 'TWO', 'Two', 'two')).toEqual([
      { value: 'one', label: 'One · Operador' },
    ]);
  });
  it('clears the secondary reviewer when the new primary matches it', () => {
    const changed = updateDraftReviewer(
      { ...draft, segundoResponsableId: 'TWO', segundoResponsableNombre: 'Two' },
      reviewers,
      'responsableId',
      'two',
    );
    expect(changed).toMatchObject({
      responsableId: 'two',
      responsableNombre: 'Two',
      segundoResponsableId: '',
      segundoResponsableNombre: '',
    });
  });
});
