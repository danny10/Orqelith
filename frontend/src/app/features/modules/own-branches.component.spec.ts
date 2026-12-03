import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Subject } from 'rxjs';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { AuthTokens } from '../../core/api/contracts';
import { OwnBranchesApi } from '../../core/api/own-branches.api';
import { OwnBranchesPage } from '../../core/api/own-branches.contracts';
import { Roles } from '../../core/auth/roles';
import { SessionStore } from '../../core/auth/session.store';
import { OwnBranchesComponent } from './own-branches.component';

function setup(role: string = Roles.operator) {
  const token: AuthTokens = {
    userId: 'actor',
    email: 'actor@example.test',
    roles: [role],
    accessToken: 'synthetic',
    accessTokenExpiresAtUtc: '2099-01-01T00:00:00Z',
  };
  const session = {
    tokens: signal<AuthTokens | null>(token),
    roles: signal([role]),
    organizationId: signal<string | null>('org'),
    contextId: signal<string | null>('ctx'),
    contextChanging: signal(false),
    passwordChangeRequired: signal(false),
  };
  const responses: Subject<OwnBranchesPage>[] = [];
  const list = vi.fn((_page: number, _size: number) => {
    const response = new Subject<OwnBranchesPage>();
    responses.push(response);
    return response;
  });
  TestBed.configureTestingModule({
    providers: [
      { provide: SessionStore, useValue: session },
      { provide: OwnBranchesApi, useValue: { list } },
    ],
  });
  const fixture = TestBed.createComponent(OwnBranchesComponent);
  fixture.detectChanges();
  return { fixture, component: fixture.componentInstance, session, responses, list };
}
function page(org = 'org', ctx = 'ctx', number = 1): OwnBranchesPage {
  return {
    organizacionId: org,
    contextoId: ctx,
    pagina: number,
    hayMas: true,
    sucursales: [{ id: 'a', codigo: 'A', nombre: 'Synthetic branch' }],
  };
}
afterEach(() => TestBed.resetTestingModule());
describe('Own branches', () => {
  it('does not query for an administrator', () => {
    const s = setup(Roles.companyAdmin);
    expect(s.component.visible()).toBe(false);
    expect(s.list).not.toHaveBeenCalled();
  });
  it('rejects a response from a different tenant and allows retry', () => {
    const s = setup();
    s.responses[0].next(page('other'));
    s.responses[0].complete();
    s.fixture.detectChanges();
    expect(s.component.view()?.kind).toBe('error');
    s.component.reload();
    s.fixture.detectChanges();
    s.responses[1].next(page());
    s.responses[1].complete();
    s.fixture.detectChanges();
    expect(s.component.view()?.kind).toBe('ready');
    expect(s.fixture.nativeElement.textContent).toContain('Synthetic branch');
  });
  it('removes prior tenant data on context change and ignores obsolete emissions', () => {
    const s = setup(Roles.consultation);
    s.responses[0].next(page());
    expect(s.component.view()?.kind).toBe('ready');
    s.session.contextChanging.set(true);
    s.fixture.detectChanges();
    s.responses[0].next(page());
    expect(s.component.view()).toBeNull();
    s.session.organizationId.set('other');
    s.session.contextId.set('new');
    s.session.contextChanging.set(false);
    s.fixture.detectChanges();
    expect(s.component.view()).toBeNull();
    s.responses[1].next(page('other', 'new'));
    expect(s.component.view()?.kind).toBe('ready');
  });
});
