import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { of, Subject, throwError } from 'rxjs';
import { describe, expect, it, vi } from 'vitest';
import { SessionStore } from '../../core/auth/session.store';
import { AuthTokens, Paged } from '../../core/api/contracts';
import { WriteConflict } from '../../shared/ui/write-conflict';
import { PersonalAccount, PersonalAccountsApi } from '../../core/api/personal-accounts.api';
import { PersonalAccountsComponent } from './personal-accounts.component';

function setup() {
  const token: AuthTokens = {
    userId: 'user',
    email: 'test@example.test',
    accessToken: 'test',
    accessTokenExpiresAtUtc: '2099-01-01T00:00:00Z',
    roles: ['AdministradorGlobal'],
  };
  const session = {
    tokens: signal(token),
    organizationId: signal(null),
    contextChanging: signal(false),
    passwordChangeRequired: signal(false),
    roles: signal(['AdministradorGlobal']),
    sessionId: 'session',
    contextId: signal('context'),
  };
  const account: PersonalAccount = {
    usuarioId: 'target',
    nombreCompleto: 'Usuario',
    email: null,
    activo: true,
    cambioContrasenaPendiente: false,
    version: 'v1',
  };
  const initial: Paged<PersonalAccount> = {
    pagina: 1,
    tamanoPagina: 20,
    totalRegistros: 1,
    totalPaginas: 1,
    registros: [account],
  };
  const list = vi.fn(() => of(initial));
  const state = vi.fn(() => throwError(() => new HttpErrorResponse({ status: 409 })));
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
      { provide: PersonalAccountsApi, useValue: { list, state, create: vi.fn() } },
    ],
  });
  TestBed.overrideComponent(PersonalAccountsComponent, {
    set: { template: '', providers: [WriteConflict, { provide: MatDialog, useValue: { open } }] },
  });
  const fixture = TestBed.createComponent(PersonalAccountsComponent);
  expect(fixture.debugElement.injector.get(MatDialog).open).toBe(open);
  fixture.detectChanges();
  fixture.detectChanges();
  return { component: fixture.componentInstance, account, initial, list, state, closed };
}

describe('Cuentas personales: recuperación de conflictos', () => {
  it('closes a completed operation without reactivating an account already deactivated', () => {
    const { component, account, initial, list, state } = setup();
    component.begin(account);
    component.editReason('Motivo de prueba');
    list.mockReturnValue(
      of({ ...initial, registros: [{ ...account, activo: false, version: 'v2' }] }),
    );
    component.save();
    expect(component.currentDraft()).toBeNull();
    expect(component.writeConflict.blocked()).toBe(false);
    expect(component.writeConflict.presenting()).toBe(true);
    component.save();
    expect(state).toHaveBeenCalledTimes(1);
  });
  it('requires explicit reconfirmation and then a separate save', () => {
    const { component, account, initial, list, state, closed } = setup();
    component.begin(account);
    component.editReason('Motivo de prueba');
    list.mockReturnValue(of({ ...initial, registros: [{ ...account, version: 'v2' }] }));
    component.save();
    expect(closed).toHaveLength(1);
    closed[0].next(new Map([['state', ['Inactiva']]]));
    closed[0].complete();
    expect(component.currentDraft()?.account?.version).toBe('v2');
    expect(component.currentDraft()?.motivo).toBe('Motivo de prueba');
    expect(state).toHaveBeenCalledTimes(1);
    component.save();
    expect(state).toHaveBeenLastCalledWith('target', false, 'v2', 'Motivo de prueba');
  });
});
