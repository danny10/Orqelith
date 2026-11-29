import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { of, Subject, throwError } from 'rxjs';
import { describe, expect, it, vi } from 'vitest';
import { SessionStore } from '../../core/auth/session.store';
import { AuthTokens } from '../../core/api/contracts';
import { WriteConflict } from '../../shared/ui/write-conflict';
import { StructureApi } from '../../core/api/structure.api';
import { Unit, UnitsPage } from '../../core/api/structure.contracts';
import { StructureComponent } from './structure.component';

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
  const unit: Unit = {
    id: 'unit',
    tipo: 'sucursal',
    codigo: 'S1',
    nombre: 'Original',
    activa: true,
    version: 'v1',
  };
  const initial: UnitsPage = {
    organizacionId: 'org',
    contextoId: 'ctx',
    pagina: 1,
    hayMas: false,
    unidades: [unit],
  };
  const latest: UnitsPage = { ...initial, unidades: [{ ...unit, nombre: 'A', version: 'v2' }] };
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
      { provide: StructureApi, useValue: { list, update, create: vi.fn() } },
    ],
  });
  TestBed.overrideComponent(StructureComponent, {
    set: { template: '', providers: [WriteConflict, { provide: MatDialog, useValue: { open } }] },
  });
  const fixture = TestBed.createComponent(StructureComponent);
  expect(fixture.debugElement.injector.get(MatDialog).open).toBe(open);
  fixture.detectChanges();
  fixture.detectChanges();
  return {
    fixture,
    component: fixture.componentInstance,
    unit,
    latest,
    list,
    update,
    closed,
    session,
  };
}

describe('Estructura: recuperación de conflictos', () => {
  it('keeps name and reason, requires a state decision and uses the new version only on explicit save', () => {
    const { component, unit, latest, list, update, closed } = setup();
    component.begin(unit);
    component.edit('nombre', 'B');
    component.edit('motivo', 'Motivo de prueba');
    component.setActive(false);
    component.save();
    expect(update).toHaveBeenCalledTimes(1);
    expect(component.writeConflict.blocked()).toBe(true);
    list.mockReturnValue(of(latest));
    component.reviewDifferences();
    closed[1].next(
      new Map([
        ['name', ['B']],
        ['active', ['Activa']],
      ]),
    );
    closed[1].complete();
    expect(component.activeDraft()?.nombre).toBe('B');
    expect(component.activeDraft()?.motivo).toBe('Motivo de prueba');
    expect(component.activeDraft()?.activa).toBe(true);
    expect(component.activeDraft()?.version).toBe('v2');
    expect(update).toHaveBeenCalledTimes(1);
    component.save();
    expect(update).toHaveBeenLastCalledWith('unit', {
      organizacionId: 'org',
      contextoId: 'ctx',
      nombre: 'B',
      motivo: 'Motivo de prueba',
      activa: true,
      version: 'v2',
    });
    expect(component.writeConflict.blocked()).toBe(true);
  });
  it('ignores review results after context changes', () => {
    const { component, unit, latest, list, update, closed, session } = setup();
    component.begin(unit);
    component.edit('nombre', 'B');
    component.edit('motivo', 'Motivo de prueba');
    component.save();
    list.mockReturnValue(of(latest));
    expect(closed).toHaveLength(1);
    closed[0].next('review');
    closed[0].complete();
    expect(closed).toHaveLength(2);
    expect(component.writeConflict.blocked()).toBe(true);
    session.contextId.set('other');
    closed[1].next(
      new Map([
        ['name', ['A']],
        ['active', ['Activa']],
      ]),
    );
    closed[1].complete();
    expect(component.activeDraft()).toBeNull();
    expect(update).toHaveBeenCalledTimes(1);
  });
  it('recovers compatible changes without a redundant comparison or automatic write', () => {
    const { component, unit, latest, list, update, closed } = setup();
    component.begin(unit);
    component.edit('motivo', 'Motivo de prueba');
    component.save();
    list.mockReturnValue(of(latest));
    expect(closed).toHaveLength(1);
    closed[0].next('review');
    closed[0].complete();
    expect(closed).toHaveLength(1);
    expect(component.activeDraft()?.nombre).toBe('A');
    expect(component.activeDraft()?.motivo).toBe('Motivo de prueba');
    expect(component.activeDraft()?.version).toBe('v2');
    expect(component.writeConflict.blocked()).toBe(false);
    expect(component.writeConflict.editorPaused()).toBe(false);
    expect(update).toHaveBeenCalledTimes(1);
  });
});
