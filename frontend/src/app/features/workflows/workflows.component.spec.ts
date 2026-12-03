import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { describe, expect, it, vi } from 'vitest';
import type { AuthTokens } from '../../core/api/contracts';
import type {
  Rule,
  Reviewer,
  ApprovalRequest,
  WorkflowPage,
} from '../../core/api/workflow.contracts';
import { SessionStore } from '../../core/auth/session.store';
import { WorkflowApi } from '../../core/api/workflow.api';
import { Roles } from '../../core/auth/roles';
import { WorkflowsComponent } from './workflows.component';

const rule: Rule = {
  codigo: 'A1',
  nombre: 'Regla',
  responsableId: 'reviewer',
  activa: true,
  version: 'v1',
};
function page<T>(items: readonly T[]): WorkflowPage<T> {
  return { organizacionId: 'org', contextoId: 'ctx', pagina: 1, hayMas: false, items };
}
function setup() {
  const token: AuthTokens = {
    userId: 'actor',
    email: 'test@example.test',
    roles: [Roles.companyAdmin],
    organizationId: 'org',
    contextId: 'ctx',
    accessToken: `x.${btoa(JSON.stringify({ orq_permission: ['usuarios.manage'] }))}.x`,
    accessTokenExpiresAtUtc: '2099-01-01T00:00:00Z',
  };
  const session = {
    tokens: signal<AuthTokens | null>(token),
    organizationId: signal<string | null>('org'),
    contextId: signal<string | null>('ctx'),
    contextChanging: signal(false),
    sessionId: 'session',
  };
  const rules = vi.fn(() => of({ ...page([rule]), admiteSolicitudes: true }));
  const requests = vi.fn(() => of(page<ApprovalRequest>([])));
  const reviewers = vi.fn(() =>
    of(page<Reviewer>([{ usuarioId: 'reviewer', nombre: 'Revisor', rol: Roles.companyAdmin }])),
  );
  const saveRule = vi.fn(() => of(rule));
  const submit = vi.fn();
  const decide = vi.fn();
  TestBed.configureTestingModule({
    providers: [
      { provide: SessionStore, useValue: session },
      { provide: WorkflowApi, useValue: { rules, requests, reviewers, saveRule, submit, decide } },
    ],
  });
  TestBed.overrideComponent(WorkflowsComponent, { set: { template: '' } });
  const fixture = TestBed.createComponent(WorkflowsComponent);
  fixture.detectChanges();
  fixture.detectChanges();
  return {
    fixture,
    component: fixture.componentInstance,
    session,
    saveRule,
    submit,
    decide,
    rules,
    requests,
    reviewers,
  };
}
describe('Workflow component characterization', () => {
  it('never writes a draft from an obsolete context', () => {
    const { fixture, component, session, saveRule, submit, decide } = setup();
    component.beginRule(rule);
    fixture.detectChanges();
    expect(component.activeDraft()?.kind).toBe('rule');
    component.edit('motivo', 'Motivo válido');
    session.contextChanging.set(true);
    component.save();
    expect(component.activeDraft()).toBeNull();
    expect(saveRule).not.toHaveBeenCalled();
    expect(submit).not.toHaveBeenCalled();
    expect(decide).not.toHaveBeenCalled();
  });
});

describe('Workflow read-side state', () => {
  it('applies filters to both read queries without submitting changes', () => {
    const s = setup();
    s.component.ruleSearch = ' rule ';
    s.component.requestSearch = ' request ';
    s.component.requestStatus = 'pendiente';
    s.component.applyFilters();
    s.fixture.detectChanges();
    expect(s.rules).toHaveBeenLastCalledWith(1, 'rule', s.component.ruleSize());
    expect(s.requests).toHaveBeenLastCalledWith(
      1,
      'request',
      'pendiente',
      s.component.requestSize(),
    );
    expect(s.saveRule).not.toHaveBeenCalled();
  });
  it('hides old read results immediately after changing context', () => {
    const s = setup();
    expect(s.component.view()?.data).not.toBeNull();
    s.session.contextChanging.set(true);
    expect(s.component.view()).toBeNull();
  });
});
