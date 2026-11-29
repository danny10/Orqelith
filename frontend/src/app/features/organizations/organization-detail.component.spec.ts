import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { of, Subject } from 'rxjs';
import { describe, expect, it, vi } from 'vitest';
import { OrganizationManagementApi } from '../../core/api/organization-management.api';
import { DetailResponse, organizationData } from '../../core/api/organization-management.contracts';
import { SessionStore } from '../../core/auth/session.store';
import { GeographyService } from '../../shared/ui/geography.service';
import { NotificationService } from '../../shared/ui/notification.service';
import { WriteConflict } from '../../shared/ui/write-conflict';
import { OrganizationDetailComponent } from './organization-detail.component';
import { MergePlan, resolveMerge } from '../../shared/ui/concurrency-merge';

function record(nombre: string, rowVersion: string): DetailResponse {
  return {
    puedeEditar: true,
    datos: { ...organizationData(), id: 'org', nombre, rowVersion, activa: true },
  };
}

function setup(withConflict = true) {
  const original = record('Original', 'v1');
  const latest = record('Primero', 'v2');
  const session = {
    roles: signal(['AdministradorGlobal']),
    tokens: signal({ userId: 'user' }),
    sessionId: 'session',
    contextId: signal('context'),
    organizationId: signal(null),
    contextChanging: signal(false),
    loggedIn: signal(true),
  };
  const detail = vi.fn(() => of(original));
  const writes: Subject<DetailResponse>[] = [];
  const update = vi.fn(() => {
    const write = new Subject<DetailResponse>();
    writes.push(write);
    return write.asObservable();
  });
  const closed: Subject<unknown>[] = [];
  const plans: MergePlan<string>[] = [];
  const open = vi.fn((_component: unknown, config: { data: unknown }) => {
    if (config.data && typeof config.data === 'object' && 'groups' in config.data)
      plans.push(config.data as MergePlan<string>);
    const result = new Subject<unknown>();
    closed.push(result);
    return { close: vi.fn(), afterClosed: () => result.asObservable() };
  });
  const params = convertToParamMap({ id: 'org' });
  TestBed.configureTestingModule({
    providers: [
      { provide: SessionStore, useValue: session },
      { provide: OrganizationManagementApi, useValue: { detail, update } },
      {
        provide: ActivatedRoute,
        useValue: {
          snapshot: { routeConfig: { path: 'organizaciones/:id' }, paramMap: params },
          paramMap: of(params),
        },
      },
      { provide: Router, useValue: { navigateByUrl: vi.fn(), navigate: vi.fn() } },
      { provide: GeographyService, useValue: { load: vi.fn() } },
      { provide: NotificationService, useValue: { success: vi.fn() } },
      { provide: MatDialog, useValue: { open } },
    ],
  });
  TestBed.overrideComponent(OrganizationDetailComponent, {
    set: { template: '', providers: [WriteConflict, { provide: MatDialog, useValue: { open } }] },
  });
  const fixture = TestBed.createComponent(OrganizationDetailComponent);
  fixture.detectChanges();
  fixture.detectChanges();
  const component = fixture.componentInstance;
  if (!withConflict) {
    return { fixture, component, update, writes, closed, plans, session, detail };
  }
  component.startEdit();
  component.companyForm.controls['nombre'].setValue('Segundo');
  component.companyForm.controls['telefono'].setValue('123');
  component.save();
  expect(update).toHaveBeenCalledWith('org', expect.objectContaining({ nombre: 'Segundo' }), 'v1');
  detail.mockReturnValue(of(latest));
  writes[0].error(new HttpErrorResponse({ status: 409 }));
  fixture.detectChanges();
  return { fixture, component, update, writes, closed, plans, session, detail };
}

describe('Organization conflict recovery', () => {
  it('keeps the draft on dismiss, merges independent edits and checks concurrency again', () => {
    const { component, update, writes, closed, plans } = setup();
    expect(component.conflict()).toBe(true);
    closed[0].next(false);
    closed[0].complete();
    component.save();
    expect(update).toHaveBeenCalledTimes(1);
    component.reviewDifferences();
    expect(plans[0].conflicts).toEqual(['nombre']);
    closed[1].next(resolveMerge(plans[0], new Map([['nombre', 'current']])));
    closed[1].complete();
    expect(component.editing()).toBe(true);
    expect(component.companyForm.controls['nombre'].value).toBe('Primero');
    expect(component.companyForm.controls['telefono'].value).toBe('123');
    expect(component.conflict()).toBe(false);
    expect(update).toHaveBeenCalledTimes(1);
    component.save();
    expect(update).toHaveBeenLastCalledWith(
      'org',
      expect.objectContaining({ nombre: 'Primero', telefono: '123' }),
      'v2',
    );
    writes[1].error(new HttpErrorResponse({ status: 409 }));
    expect(component.conflict()).toBe(true);
    expect(component.companyForm.controls['telefono'].value).toBe('123');
  });
  it('ignores a review result after a context transition', () => {
    const { component, closed, plans, session, update } = setup();
    component.reviewDifferences();
    session.contextChanging.set(true);
    closed[1].next(resolveMerge(plans[0], new Map([['nombre', 'draft']])));
    closed[1].complete();
    expect(component.conflict()).toBe(true);
    expect(update).toHaveBeenCalledTimes(1);
    expect(component.info()?.datos.rowVersion).toBe('v1');
  });
  it('keeps the draft when edit permission is no longer available', () => {
    const { component, detail, plans, update } = setup();
    detail.mockReturnValue(of({ ...record('Primero', 'v2'), puedeEditar: false }));
    component.reviewDifferences();
    expect(plans).toHaveLength(0);
    expect(component.conflict()).toBe(true);
    expect(component.companyForm.controls['nombre'].value).toBe('Segundo');
    expect(update).toHaveBeenCalledTimes(1);
  });
});

describe('Organization read-only foreground refresh', () => {
  it('refreshes the visible detail on focus without loading or writing', () => {
    const { component, detail, update } = setup(false);
    const visibility = vi.spyOn(document, 'visibilityState', 'get').mockReturnValue('visible');
    try {
      const response = new Subject<DetailResponse>();
      detail.mockReturnValue(response.asObservable());
      window.dispatchEvent(new Event('focus'));
      expect(detail).toHaveBeenCalledTimes(2);
      expect(component.loading()).toBe(false);
      response.next(record('Actualizado', 'v2'));
      response.complete();
      expect(component.info()?.datos.nombre).toBe('Actualizado');
      component.startEdit();
      expect(component.companyForm.controls['nombre'].value).toBe('Actualizado');
      expect(update).not.toHaveBeenCalled();
    } finally {
      visibility.mockRestore();
    }
  });

  it('does not refresh during editing or change the original version', () => {
    const { component, detail, update } = setup(false);
    const visibility = vi.spyOn(document, 'visibilityState', 'get').mockReturnValue('visible');
    try {
      component.startEdit();
      component.companyForm.controls['nombre'].setValue('Borrador');
      window.dispatchEvent(new Event('focus'));
      expect(detail).toHaveBeenCalledTimes(1);
      expect(component.companyForm.controls['nombre'].value).toBe('Borrador');
      component.save();
      expect(update).toHaveBeenCalledWith(
        'org',
        expect.objectContaining({ nombre: 'Borrador' }),
        'v1',
      );
    } finally {
      visibility.mockRestore();
    }
  });

  it('ignores a pending read when editing starts', () => {
    const { component, detail } = setup(false);
    const visibility = vi.spyOn(document, 'visibilityState', 'get').mockReturnValue('visible');
    try {
      const response = new Subject<DetailResponse>();
      detail.mockReturnValue(response.asObservable());
      window.dispatchEvent(new Event('focus'));
      component.startEdit();
      component.companyForm.controls['nombre'].setValue('Borrador');
      response.next(record('Actualizado', 'v2'));
      response.complete();
      expect(component.info()?.datos.rowVersion).toBe('v1');
      expect(component.companyForm.controls['nombre'].value).toBe('Borrador');
    } finally {
      visibility.mockRestore();
    }
  });

  it('ignores a pending read after a context transition', () => {
    const { component, detail, session } = setup(false);
    const visibility = vi.spyOn(document, 'visibilityState', 'get').mockReturnValue('visible');
    try {
      const response = new Subject<DetailResponse>();
      detail.mockReturnValue(response.asObservable());
      window.dispatchEvent(new Event('focus'));
      session.contextChanging.set(true);
      response.next(record('Actualizado', 'v2'));
      response.complete();
      expect(component.info()?.datos.rowVersion).toBe('v1');
    } finally {
      visibility.mockRestore();
    }
  });

  it('keeps the visible detail after a transient failure and does not show a loading state', () => {
    const { component, detail } = setup(false);
    const visibility = vi.spyOn(document, 'visibilityState', 'get').mockReturnValue('visible');
    try {
      const response = new Subject<DetailResponse>();
      detail.mockReturnValue(response.asObservable());
      window.dispatchEvent(new Event('focus'));
      response.error(new HttpErrorResponse({ status: 503 }));
      expect(component.info()?.datos.rowVersion).toBe('v1');
      expect(component.loading()).toBe(false);
      expect(component.error()).toBe('');
    } finally {
      visibility.mockRestore();
    }
  });
});
