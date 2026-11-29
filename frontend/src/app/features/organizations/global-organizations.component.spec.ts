import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { Router } from '@angular/router';
import { Observable, of, Subject, throwError } from 'rxjs';
import { describe, expect, it, vi } from 'vitest';
import { OrganizationManagementApi } from '../../core/api/organization-management.api';
import {
  AdminOrganization,
  OrganizationBatchResult,
  OrganizationImpact,
  OrganizationPage,
  OrganizationSelection,
} from '../../core/api/organization-management.contracts';
import { ContextNavigationService } from '../../core/auth/context-navigation.service';
import { SessionStore } from '../../core/auth/session.store';
import { ConfirmReasonComponent } from '../../shared/ui/confirm-reason.component';
import { GeographyService } from '../../shared/ui/geography.service';
import { NotificationService } from '../../shared/ui/notification.service';
import { OperationResultDialogComponent } from '../../shared/ui/operation-result-dialog.component';
import { WriteConflict } from '../../shared/ui/write-conflict';
import { GlobalOrganizationsComponent } from './global-organizations.component';

function org(id: string, activa: boolean, rowVersion = 'v1'): AdminOrganization {
  return { id, nombre: `Organización ${id}`, activa, rowVersion, usuarios: 0 };
}
function page(rows: AdminOrganization[]): OrganizationPage {
  return {
    pagina: 1,
    tamanoPagina: 100,
    totalRegistros: rows.length,
    totalPaginas: rows.length ? 1 : 0,
    registros: rows,
    resumen: {
      total: rows.length,
      activas: rows.filter((row) => row.activa).length,
      inactivas: rows.filter((row) => !row.activa).length,
    },
  };
}
function conflict(detail = 'Los datos cambiaron.') {
  return new HttpErrorResponse({ status: 409, error: { detail } });
}
const impact: OrganizationImpact = {
  organizaciones: 1,
  usuariosAfectados: 0,
  cuentasDesactivadas: 0,
  cuentasConAcceso: 0,
  cuentasReactivadas: 0,
};
const result: OrganizationBatchResult = {
  impacto: impact,
  sesionesRevocadas: 0,
  organizaciones: [],
};

function setup(rows: AdminOrganization[]) {
  const session = {
    roles: signal(['AdministradorGlobal']),
    tokens: signal({ userId: 'global' }),
    sessionId: 'session',
    contextId: signal('context'),
    organizationId: signal<string | null>(null),
    contextChanging: signal(false),
  };
  const list = vi.fn(() => of(page(rows)));
  const stateSelection = vi.fn<(ids: string[]) => Observable<OrganizationPage>>(() =>
    of(page(rows)),
  );
  const stateImpact = vi.fn<
    (selection: OrganizationSelection[], active: boolean) => Observable<OrganizationImpact>
  >(() => of(impact));
  const batchState = vi.fn<
    (
      selection: OrganizationSelection[],
      active: boolean,
      reason: string,
    ) => Observable<OrganizationBatchResult>
  >(() => of(result));
  const dialogs: { component: unknown; data: unknown; closed: Subject<unknown> }[] = [];
  const open = vi.fn((component: unknown, config: { data: unknown }) => {
    const closed = new Subject<unknown>();
    dialogs.push({ component, data: config.data, closed });
    return { close: vi.fn(), afterClosed: () => closed.asObservable() };
  });
  TestBed.configureTestingModule({
    providers: [
      { provide: SessionStore, useValue: session },
      {
        provide: OrganizationManagementApi,
        useValue: { list, stateSelection, stateImpact, batchState },
      },
      { provide: ContextNavigationService, useValue: { change: vi.fn() } },
      { provide: Router, useValue: { navigateByUrl: vi.fn() } },
      { provide: GeographyService, useValue: { load: vi.fn() } },
      { provide: NotificationService, useValue: { success: vi.fn() } },
      { provide: MatDialog, useValue: { open } },
    ],
  });
  TestBed.overrideComponent(GlobalOrganizationsComponent, {
    set: { template: '', providers: [WriteConflict, { provide: MatDialog, useValue: { open } }] },
  });
  const fixture = TestBed.createComponent(GlobalOrganizationsComponent);
  fixture.detectChanges();
  const component = fixture.componentInstance;
  function close(index: number, value: unknown) {
    dialogs[index].closed.next(value);
    dialogs[index].closed.complete();
  }
  return { component, session, list, stateSelection, stateImpact, batchState, dialogs, close };
}

describe('Global organization state operations', () => {
  it.each([true, false])(
    'filters a mixed selection for action %s before impact and write',
    (active) => {
      const a = org('a', true);
      const b = org('b', false);
      const { component, stateImpact, batchState, dialogs, close } = setup([a, b]);
      component.toggleAll();
      expect(component.canEnable()).toBe(true);
      expect(component.canDisable()).toBe(true);
      const target = active ? b : a;
      const selection = [{ id: target.id, rowVersion: 'v1' }];
      component.beginBatch(active);
      expect(stateImpact).toHaveBeenCalledTimes(1);
      expect(stateImpact).toHaveBeenCalledWith(selection, active);
      expect(dialogs[0].component).toBe(ConfirmReasonComponent);
      expect(dialogs[0].data).toMatchObject({ items: [target.nombre] });
      expect(batchState).not.toHaveBeenCalled();
      component.beginBatch(!active);
      expect(dialogs).toHaveLength(1);
      close(0, 'Motivo');
      expect(batchState).toHaveBeenCalledTimes(1);
      expect(batchState).toHaveBeenCalledWith(selection, active, 'Motivo');
      expect(component.selected()).toEqual([]);
      expect(component.operationBusy()).toBe(false);
    },
  );

  it('shows the business rejection during preview, without a comparator or write', () => {
    const b = org('b', false);
    const { component, stateImpact, stateSelection, batchState, dialogs, close, list } = setup([b]);
    const detail =
      'Cada organización necesita un administrador habilitado o suspendido por organización.';
    stateImpact.mockReturnValueOnce(throwError(() => conflict(detail)));
    component.toggle(b);
    component.beginBatch(true);
    expect(stateSelection).toHaveBeenCalledTimes(1);
    expect(stateSelection).toHaveBeenCalledWith(['b']);
    expect(dialogs).toHaveLength(1);
    expect(dialogs[0].component).toBe(OperationResultDialogComponent);
    expect(dialogs[0].data).toMatchObject({
      title: 'No se puede continuar',
      description: detail,
      success: false,
    });
    expect(batchState).not.toHaveBeenCalled();
    expect(component.operationBusy()).toBe(true);
    close(0, true);
    expect(component.selected()).toEqual([]);
    expect(component.operationBusy()).toBe(false);
    expect(list).toHaveBeenCalledTimes(2);
  });

  it('does not request a write if preview finds all selected organizations already processed', () => {
    const b = org('b', false);
    const { component, stateImpact, stateSelection, batchState, dialogs } = setup([b]);
    stateImpact.mockReturnValueOnce(throwError(() => conflict()));
    stateSelection.mockReturnValueOnce(of(page([org('b', true, 'v2')])));
    component.beginState(b);
    expect(dialogs).toHaveLength(1);
    expect(dialogs[0].component).toBe(OperationResultDialogComponent);
    expect(dialogs[0].data).toMatchObject({ title: 'Operación ya realizada', success: true });
    expect(batchState).not.toHaveBeenCalled();
  });

  it('does not resend a write if a competing request completed the whole selection', () => {
    const b = org('b', false);
    const { component, batchState, stateSelection, dialogs, close } = setup([b]);
    batchState.mockReturnValueOnce(throwError(() => conflict()));
    stateSelection.mockReturnValueOnce(of(page([org('b', true, 'v2')])));
    component.beginState(b);
    close(0, 'Motivo');
    expect(dialogs[1].component).toBe(OperationResultDialogComponent);
    expect(dialogs[1].data).toMatchObject({ title: 'Operación ya realizada', success: true });
    expect(batchState).toHaveBeenCalledTimes(1);
  });

  it('recalculates impact for the remaining original IDs and preserves the reason', () => {
    const a = org('a', true);
    const b = org('b', true);
    const c = org('c', false);
    const { component, stateImpact, stateSelection, batchState, dialogs, close } = setup([a, b, c]);
    component.toggleAll();
    batchState.mockReturnValueOnce(throwError(() => conflict()));
    stateSelection.mockReturnValueOnce(of(page([org('a', false, 'v2'), org('b', true, 'v3')])));
    component.beginBatch(false);
    close(0, 'Motivo original');
    expect(stateSelection).toHaveBeenCalledTimes(1);
    expect(stateSelection).toHaveBeenCalledWith(['a', 'b']);
    expect(stateImpact).toHaveBeenLastCalledWith([{ id: 'b', rowVersion: 'v3' }], false);
    expect(dialogs).toHaveLength(2);
    expect(dialogs[1].component).toBe(ConfirmReasonComponent);
    expect(dialogs[1].data).toMatchObject({ items: [b.nombre], initialReason: 'Motivo original' });
    expect(batchState).toHaveBeenCalledTimes(1);
    close(1, 'Motivo confirmado');
    expect(batchState).toHaveBeenLastCalledWith(
      [{ id: 'b', rowVersion: 'v3' }],
      false,
      'Motivo confirmado',
    );
    expect(batchState).toHaveBeenCalledTimes(2);
  });

  it('revalidates stale versions before the first confirmation and permits cancellation', () => {
    const b = org('b', false);
    const { component, stateImpact, stateSelection, batchState, dialogs, close } = setup([b]);
    stateImpact.mockReturnValueOnce(throwError(() => conflict()));
    stateSelection.mockReturnValueOnce(of(page([org('b', false, 'v2')])));
    component.beginState(b);
    expect(stateImpact).toHaveBeenLastCalledWith([{ id: 'b', rowVersion: 'v2' }], true);
    expect(dialogs).toHaveLength(1);
    expect(dialogs[0].component).toBe(ConfirmReasonComponent);
    close(0, null);
    expect(batchState).not.toHaveBeenCalled();
    expect(component.operationBusy()).toBe(false);
  });

  it('stops a second stale preview without automatically retrying another preview', () => {
    const b = org('b', false);
    const { component, stateImpact, stateSelection, batchState, dialogs } = setup([b]);
    stateImpact.mockReturnValue(throwError(() => conflict()));
    stateSelection.mockReturnValueOnce(of(page([org('b', false, 'v2')])));
    stateSelection.mockReturnValueOnce(of(page([org('b', false, 'v3')])));
    component.beginState(b);
    expect(stateImpact).toHaveBeenCalledTimes(2);
    expect(stateSelection).toHaveBeenCalledTimes(2);
    expect(dialogs).toHaveLength(1);
    expect(dialogs[0].data).toMatchObject({ title: 'No se puede continuar' });
    expect(batchState).not.toHaveBeenCalled();
  });

  it('rejects an incomplete or substituted selection without proceeding', () => {
    const b = org('b', false);
    const { component, stateImpact, stateSelection, batchState, dialogs } = setup([b]);
    stateImpact.mockReturnValueOnce(throwError(() => conflict()));
    stateSelection.mockReturnValueOnce(of(page([org('other', false, 'v2')])));
    component.beginState(b);
    expect(dialogs[0].component).toBe(OperationResultDialogComponent);
    expect(dialogs[0].data).toMatchObject({
      title: 'No se puede continuar',
      description: expect.stringContaining('selección completa'),
    });
    expect(batchState).not.toHaveBeenCalled();
  });

  it('retries only the state read on explicit request after a transient error', () => {
    const b = org('b', false);
    const { component, batchState, stateSelection, dialogs, close } = setup([b]);
    batchState.mockReturnValueOnce(throwError(() => conflict()));
    stateSelection.mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 0 })));
    stateSelection.mockReturnValueOnce(of(page([org('b', false, 'v2')])));
    component.beginState(b);
    close(0, 'Motivo original');
    expect(dialogs[1].data).toMatchObject({ reviewLabel: 'Volver a consultar' });
    expect(batchState).toHaveBeenCalledTimes(1);
    close(1, 'review');
    expect(dialogs[2].component).toBe(ConfirmReasonComponent);
    expect(dialogs[2].data).toMatchObject({ initialReason: 'Motivo original' });
    expect(batchState).toHaveBeenCalledTimes(1);
    close(2, null);
    expect(component.operationBusy()).toBe(false);
  });

  it('does not use a recovered selection after a context change', () => {
    const b = org('b', false);
    const { component, session, stateImpact, stateSelection, batchState, dialogs } = setup([b]);
    const read = new Subject<OrganizationPage>();
    stateImpact.mockReturnValueOnce(throwError(() => conflict()));
    stateSelection.mockReturnValueOnce(read.asObservable());
    component.beginState(b);
    session.contextId.set('other-context');
    read.next(page([org('b', false, 'v2')]));
    read.complete();
    expect(dialogs).toHaveLength(0);
    expect(batchState).not.toHaveBeenCalled();
    expect(component.operationBusy()).toBe(false);
  });

  it('blocks a pending confirmation after loss of the global role', () => {
    const b = org('b', false);
    const { component, session, batchState, close } = setup([b]);
    component.beginState(b);
    session.roles.set(['AdministradorEmpresa']);
    close(0, 'Motivo');
    expect(batchState).not.toHaveBeenCalled();
  });
});
