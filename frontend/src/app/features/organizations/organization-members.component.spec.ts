import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { of, Subject } from 'rxjs';
import { describe, expect, it, vi } from 'vitest';
import { Roles } from '../../core/auth/roles';
import { SessionStore } from '../../core/auth/session.store';
import type { ManagedMember } from '../../core/api/organization-management.contracts';
import { OrganizationManagementApi } from '../../core/api/organization-management.api';
import { NotificationService } from '../../shared/ui/notification.service';
import { MemberListStore } from './member-list.store';
import { WriteConflict } from '../../shared/ui/write-conflict';
import { OrganizationMembersComponent } from './organization-members.component';
import type { MemberDialogResult } from './member-operation-dialog.component';

function member(id: string, role: string): ManagedMember {
  return {
    usuarioId: id,
    organizacionId: 'org-a',
    organizacion: 'Empresa A',
    nombreCompleto: id,
    email: `${id}@example.test`,
    rol: role,
    permisos: '',
    activa: true,
    usuarioActivo: true,
    emailConfirmado: true,
    membresiaVersion: 'version-a',
  };
}

function setup() {
  const own = member('actor', Roles.companyAdmin);
  const administrator = member('other-admin', Roles.companyAdmin);
  const operator = member('operator', Roles.operator);
  const session = {
    roles: signal<string[]>([Roles.companyAdmin]),
    tokens: signal({ userId: 'actor' }),
    sessionId: 'sid-a',
    contextId: signal('context-a'),
    organizationId: signal('org-a'),
    contextChanging: signal(false),
  };
  const managedMembers = vi.fn(() =>
    of({
      pagina: 1,
      tamanoPagina: 20,
      totalRegistros: 3,
      totalPaginas: 1,
      registros: [own, administrator, operator],
    }),
  );
  const batch = vi.fn();
  const editAccess = vi.fn();
  const closed = new Subject<MemberDialogResult | null>();
  const close = vi.fn();
  const open = vi.fn(() => ({ close, afterClosed: () => closed.asObservable() }));
  TestBed.configureTestingModule({
    providers: [
      { provide: SessionStore, useValue: session },
      { provide: OrganizationManagementApi, useValue: { managedMembers, batch, editAccess } },
      {
        provide: ActivatedRoute,
        useValue: { snapshot: { paramMap: convertToParamMap({ id: 'org-a' }) } },
      },
      { provide: Router, useValue: { currentNavigation: signal(null) } },
      { provide: NotificationService, useValue: { success: vi.fn() } },
      { provide: MatDialog, useValue: { open } },
    ],
  });
  TestBed.overrideComponent(OrganizationMembersComponent, {
    set: {
      template: '',
      providers: [WriteConflict, MemberListStore, { provide: MatDialog, useValue: { open } }],
    },
  });
  const fixture = TestBed.createComponent(OrganizationMembersComponent);
  fixture.detectChanges();
  return {
    fixture,
    component: fixture.componentInstance,
    session,
    own,
    administrator,
    operator,
    batch,
    editAccess,
    open,
    close,
    closed,
  };
}

describe('Organization member operations', () => {
  it('company administrators cannot select themselves or other administrators', () => {
    const { component, own, administrator, operator } = setup();
    component.toggleSelected(own);
    component.toggleSelected(administrator);
    expect(component.selection()).toEqual([]);
    component.toggleAll();
    expect(component.selection()).toEqual([operator]);
    component.toggleAll();
    expect(component.selection()).toEqual([]);
  });

  it('a context change closes a batch editor and blocks its stale result', () => {
    const { fixture, component, session, operator, open, close, closed, batch, editAccess } =
      setup();
    component.toggleSelected(operator);
    component.beginBatch('disable');
    expect(open).toHaveBeenCalledTimes(1);
    session.contextChanging.set(true);
    fixture.detectChanges();
    expect(close).toHaveBeenCalledWith(null);
    closed.next({
      kind: 'batch',
      rows: [operator],
      target: '',
      reason: 'Synthetic reason',
      omitted: 0,
    });
    closed.complete();
    expect(component.mode()).toBe('none');
    expect(component.selection()).toEqual([]);
    expect(batch).not.toHaveBeenCalled();
    expect(editAccess).not.toHaveBeenCalled();
  });
});
