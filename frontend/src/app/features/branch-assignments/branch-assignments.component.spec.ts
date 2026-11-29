import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { of, Subject, throwError } from 'rxjs';
import { describe, expect, it, vi } from 'vitest';
import { SessionStore } from '../../core/auth/session.store';
import { AuthTokens } from '../../core/api/contracts';
import { WriteConflict } from '../../shared/ui/write-conflict';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { BranchAssignmentApi } from '../../core/api/branch-assignment.api';
import { BranchAssignmentPage, BranchMember } from '../../core/api/branch-assignment.contracts';
import { BranchAssignmentsComponent } from './branch-assignments.component';

function setup() {
  const token: AuthTokens = {
    userId: 'user',
    email: 'test@example.test',
    accessToken: `x.${btoa(JSON.stringify({ orq_permission: ['usuarios.manage'] }))}.x`,
    accessTokenExpiresAtUtc: '2099-01-01T00:00:00Z',
    roles: ['AdministradorEmpresa'],
    organizationId: 'org',
    contextId: 'ctx',
  };
  const session = {
    tokens: signal(token),
    organizationId: signal('org'),
    contextId: signal('ctx'),
    sessionId: 'session',
    contextChanging: signal(false),
  };
  const member: BranchMember = {
    usuarioId: 'member',
    nombre: 'Operador',
    rol: 'Operador',
    elegible: true,
    asignada: true,
    version: 'v1',
  };
  const initial: BranchAssignmentPage = {
    organizacionId: 'org',
    contextoId: 'ctx',
    sucursalId: 'branch',
    sucursal: 'Sucursal',
    sucursalActiva: true,
    pagina: 1,
    hayMas: false,
    miembros: [member],
  };
  const list = vi.fn(() => of(initial));
  const update = vi.fn(() => throwError(() => new HttpErrorResponse({ status: 409 })));
  const closed: Subject<unknown>[] = [];
  const open = vi.fn(() => {
    const result = new Subject<unknown>();
    closed.push(result);
    return { close: vi.fn(), afterClosed: () => result.asObservable() };
  });
  TestBed.configureTestingModule({
    providers: [
      { provide: SessionStore, useValue: session },
      { provide: MatDialog, useValue: { open } },
      { provide: BranchAssignmentApi, useValue: { list, update } },
      { provide: ActivatedRoute, useValue: { paramMap: of(convertToParamMap({ id: 'branch' })) } },
    ],
  });
  TestBed.overrideComponent(BranchAssignmentsComponent, {
    set: { template: '', providers: [WriteConflict, { provide: MatDialog, useValue: { open } }] },
  });
  const fixture = TestBed.createComponent(BranchAssignmentsComponent);
  expect(fixture.debugElement.injector.get(MatDialog).open).toBe(open);
  fixture.detectChanges();
  fixture.detectChanges();
  return { component: fixture.componentInstance, member, initial, list, update, closed };
}

describe('Asignaciones: recuperación de conflictos', () => {
  it('does not reverse a revocation already applied by another user', () => {
    const { component, member, initial, list, update, closed } = setup();
    component.begin(member);
    component.edit('Motivo de prueba');
    list.mockReturnValue(
      of({ ...initial, miembros: [{ ...member, asignada: false, version: 'v2' }] }),
    );
    component.save();
    expect(component.activeDraft()).toBeNull();
    expect(component.writeConflict.blocked()).toBe(false);
    expect(component.writeConflict.presenting()).toBe(true);
    expect(closed).toHaveLength(1);
    closed[0].next(true);
    closed[0].complete();
    expect(component.writeConflict.presenting()).toBe(false);
    component.save();
    expect(update).toHaveBeenCalledTimes(1);
  });
  it('reconfirms the same action without writing automatically', () => {
    const { component, member, initial, list, update, closed } = setup();
    component.begin(member);
    component.edit('Motivo de prueba');
    list.mockReturnValue(of({ ...initial, miembros: [{ ...member, version: 'v2' }] }));
    component.save();
    expect(closed).toHaveLength(1);
    closed[0].next(new Map([['state', ['Sin asignar']]]));
    closed[0].complete();
    expect(component.activeDraft()?.motivo).toBe('Motivo de prueba');
    expect(component.writeConflict.blocked()).toBe(false);
    expect(update).toHaveBeenCalledTimes(1);
    component.save();
    expect(update).toHaveBeenLastCalledWith('branch', 'member', {
      organizacionId: 'org',
      contextoId: 'ctx',
      version: 'v2',
      activa: false,
      motivo: 'Motivo de prueba',
    });
  });
});
