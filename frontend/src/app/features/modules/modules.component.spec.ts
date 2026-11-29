import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { NotificationService } from '../../shared/ui/notification.service';
import { of, Subject, throwError } from 'rxjs';
import { HttpErrorResponse } from '@angular/common/http';
import { describe, expect, it, vi } from 'vitest';
import { ModuleCatalogApi } from '../../core/api/module-catalog.api';
import { ModuleContext, ModuleEntry } from '../../core/api/module-catalog.contracts';
import { AuthTokens } from '../../core/api/contracts';
import { SessionStore } from '../../core/auth/session.store';
import { ModulesComponent } from './modules.component';
import { OwnBranchesComponent } from './own-branches.component';

@Component({ selector: 'app-own-branches', standalone: true, template: '' })
class OwnBranchesStubComponent {}

const entry: ModuleEntry = {
  codigo: 'clientes',
  dominio: 'comercial',
  nombre: 'Clientes',
  descripcion: '',
  estado: 'backend_disponible',
  puedeConsultar: true,
  puedeModificar: true,
  admiteConfiguracion: true,
  admiteAltas: true,
  version: null,
  dependencias: [],
  acciones: [],
};
const catalog: ModuleContext = {
  organizacionId: 'org',
  contextoId: 'ctx',
  puedeVerPlanificacion: true,
  puedeConfigurar: true,
  modulos: [entry],
};

function create(initial = catalog, render = false) {
  const token: AuthTokens = {
    userId: 'user',
    email: 'test@example.test',
    accessToken: 'test',
    accessTokenExpiresAtUtc: '2099-01-01T00:00:00Z',
    roles: ['AdministradorEmpresa'],
  };
  const session = {
    tokens: signal<AuthTokens | null>(token),
    organizationId: signal<string | null>('org'),
    contextId: signal<string | null>('ctx'),
    contextChanging: signal(false),
    passwordChangeRequired: signal(false),
  };
  const current = vi.fn(() => of(initial));
  const setAdmission = vi.fn(() => of(undefined));
  const closed = new Subject<string | null>();
  const close = vi.fn();
  const open = vi.fn(() => ({
    afterClosed: () => new Subject<unknown>().asObservable(),
    close,
  }));
  open.mockReturnValueOnce({ afterClosed: () => closed.asObservable(), close });
  TestBed.configureTestingModule({
    providers: [
      { provide: SessionStore, useValue: session },
      { provide: ModuleCatalogApi, useValue: { current, setAdmission } },
      { provide: MatDialog, useValue: { open } },
      { provide: NotificationService, useValue: { success: vi.fn(), error: vi.fn() } },
    ],
  });
  // Exercise the controller and actual signals independently of Material rendering.
  if (render) {
    TestBed.overrideComponent(ModulesComponent, {
      remove: { imports: [OwnBranchesComponent] },
      add: { imports: [OwnBranchesStubComponent] },
    });
  } else {
    TestBed.overrideComponent(ModulesComponent, { set: { template: '' } });
  }
  const fixture = TestBed.createComponent(ModulesComponent);
  fixture.detectChanges();
  return {
    fixture,
    component: fixture.componentInstance,
    session,
    current,
    setAdmission,
    closed,
    open,
  };
}

describe('Módulos: guardas de operación', () => {
  it('no abre el modal ni escribe si el servidor no concede configuración', () => {
    const { component, open, setAdmission } = create({ ...catalog, puedeConfigurar: false });
    component.begin(entry);
    expect(open).not.toHaveBeenCalled();
    expect(setAdmission).not.toHaveBeenCalled();
  });
  it('cancelar no produce una solicitud de escritura', () => {
    const { component, closed, open, setAdmission } = create();
    component.begin(entry);
    expect(open).toHaveBeenCalledTimes(1);
    closed.next(null);
    closed.complete();
    expect(setAdmission).not.toHaveBeenCalled();
  });
  it('no envía la confirmación si cambió el contexto', () => {
    const { component, closed, session, setAdmission } = create();
    component.begin(entry);
    session.contextChanging.set(true);
    closed.next('Motivo válido');
    closed.complete();
    expect(setAdmission).not.toHaveBeenCalled();
  });
  it('no envía una versión anterior tras actualizar el catálogo', () => {
    const { component, fixture, current, closed, setAdmission } = create();
    component.begin(entry);
    current.mockReturnValue(of({ ...catalog, modulos: [{ ...entry, version: 'nueva' }] }));
    component.reload();
    fixture.detectChanges();
    closed.next('Motivo válido');
    closed.complete();
    expect(setAdmission).not.toHaveBeenCalled();
  });
  it('muestra un conflicto sin reenviar la operación', () => {
    const { component, closed, open, setAdmission } = create();
    setAdmission.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 409 })));
    component.begin(entry);
    closed.next('Motivo válido');
    closed.complete();
    expect(setAdmission).toHaveBeenCalledTimes(1);
    expect(open).toHaveBeenCalledTimes(2);
    expect(component.saving()).toBe(false);
  });
  it('conserva el motivo, reabre la confirmación y no escribe automáticamente', () => {
    const { component, current, closed, open, setAdmission } = create();
    const review = new Subject<unknown>(),
      confirmation = new Subject<unknown>();
    open.mockReturnValueOnce({ afterClosed: () => review.asObservable(), close: vi.fn() });
    open.mockReturnValueOnce({ afterClosed: () => confirmation.asObservable(), close: vi.fn() });
    setAdmission.mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 409 })));
    component.begin(entry);
    current.mockReturnValue(of({ ...catalog, modulos: [{ ...entry, version: 'v2' }] }));
    closed.next('Motivo original');
    closed.complete();
    expect(component.conflictDraft()?.change.motivo).toBe('Motivo original');
    review.next(new Map([['state', ['Altas pausadas']]]));
    review.complete();
    expect(component.writeConflict.blocked()).toBe(false);
    expect(setAdmission).toHaveBeenCalledTimes(1);
    expect(open).toHaveBeenCalledTimes(3);
    expect(open).toHaveBeenNthCalledWith(
      3,
      expect.anything(),
      expect.objectContaining({
        data: expect.objectContaining({ initialReason: 'Motivo original' }),
      }),
    );
    confirmation.next('Motivo original');
    confirmation.complete();
    expect(setAdmission).toHaveBeenCalledTimes(2);
    expect(setAdmission).toHaveBeenLastCalledWith(
      'clientes',
      expect.objectContaining({ version: 'v2', admiteAltas: false, motivo: 'Motivo original' }),
    );
  });
  it('no revierte la admisión ni abre una confirmación vacía cuando el cambio ya fue realizado', () => {
    const { component, current, closed, open, setAdmission } = create();
    setAdmission.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 409 })));
    component.begin(entry);
    current.mockReturnValue(
      of({ ...catalog, modulos: [{ ...entry, version: 'v2', admiteAltas: false }] }),
    );
    closed.next('Motivo original');
    closed.complete();
    expect(component.conflictDraft()).toBeNull();
    expect(component.writeConflict.blocked()).toBe(false);
    expect(component.writeConflict.presenting()).toBe(true);
    expect(open).toHaveBeenCalledTimes(2);
    expect(open).toHaveBeenNthCalledWith(
      2,
      expect.anything(),
      expect.objectContaining({
        data: expect.objectContaining({ title: 'Operación ya realizada' }),
      }),
    );
    expect(setAdmission).toHaveBeenCalledTimes(1);
  });
  it('envía una única solicitud con el contexto y versión confirmados', () => {
    const { component, closed, open, setAdmission } = create();
    component.begin(entry);
    component.begin(entry);
    expect(open).toHaveBeenCalledTimes(1);
    closed.next('  Motivo válido  ');
    closed.complete();
    expect(setAdmission).toHaveBeenCalledTimes(1);
    expect(setAdmission).toHaveBeenCalledWith('clientes', {
      organizacionId: 'org',
      contextoId: 'ctx',
      admiteAltas: false,
      version: null,
      motivo: 'Motivo válido',
    });
  });
});

describe('Módulos: encabezados Emerald', () => {
  it('distingue los módulos disponibles y planificados en la plantilla real', () => {
    const planned: ModuleEntry = {
      ...entry,
      codigo: 'ventas',
      nombre: 'Ventas y CRM',
      estado: 'planificado',
      puedeConsultar: false,
      puedeModificar: false,
      admiteConfiguracion: false,
      admiteAltas: false,
    };
    const { fixture, setAdmission } = create({ ...catalog, modulos: [entry, planned] }, true);
    fixture.detectChanges();
    const root = fixture.nativeElement as HTMLElement;
    const headers = root.querySelectorAll<HTMLElement>('.module-card-header');
    expect(headers).toHaveLength(2);
    expect(headers[0].classList.contains('module-card-header-available')).toBe(true);
    expect(headers[0].textContent).toContain('Backend disponible');
    expect(headers[1].classList.contains('module-card-header-available')).toBe(false);
    expect(headers[1].textContent).toContain('Planificado');
    const cards = root.querySelectorAll<HTMLElement>('.module-card');
    expect(cards[0].querySelector('mat-card-actions button')?.textContent).toContain(
      'Pausar nuevas altas',
    );
    expect(cards[1].querySelector('mat-card-actions')).toBeNull();
    expect(cards[1].textContent).toContain('No disponible');
    expect(setAdmission).not.toHaveBeenCalled();
  });
  it('mantiene el encabezado disponible cuando se pausan altas sin conceder permisos', () => {
    const paused: ModuleEntry = {
      ...entry,
      admiteAltas: false,
      puedeConsultar: false,
      puedeModificar: false,
    };
    const { fixture, setAdmission } = create(
      { ...catalog, puedeConfigurar: false, modulos: [paused] },
      true,
    );
    fixture.detectChanges();
    const root = fixture.nativeElement as HTMLElement;
    expect(root.querySelector('.module-card-header-available')).not.toBeNull();
    expect(root.querySelector('.module-card')?.textContent).toContain('Altas pausadas');
    expect(root.querySelector('.module-access')?.textContent).toContain('Sin permiso operativo');
    expect(root.querySelector('mat-card-actions')).toBeNull();
    expect(setAdmission).not.toHaveBeenCalled();
  });
});
