import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { of, Subject } from 'rxjs';
import { describe, expect, it, vi } from 'vitest';
import { PersonalSpaceApi } from '../../core/api/personal-space.api';
import { MyPersonalSpace } from '../../core/api/personal-space.contracts';
import { SessionStore } from '../../core/auth/session.store';
import { ConflictReviewDialogComponent } from '../../shared/ui/conflict-review-dialog.component';
import { OperationResultDialogComponent } from '../../shared/ui/operation-result-dialog.component';
import { WriteConflict } from '../../shared/ui/write-conflict';
import { PersonalSpaceComponent } from './personal-space.component';

function setup(creating = false) {
  const initial: MyPersonalSpace = {
    usuarioId: 'user',
    espacio: creating ? null : { id: 'space', nombre: 'Original', version: 'v1' },
  };
  const latest: MyPersonalSpace = {
    usuarioId: 'user',
    espacio: { id: 'space', nombre: 'Primero', version: 'v2' },
  };
  const session = {
    tokens: signal({ userId: 'user' }),
    sessionId: 'session',
    contextId: signal('context'),
    organizationId: signal(null),
    contextChanging: signal(false),
  };
  const result = new Subject<MyPersonalSpace>();
  const get = vi.fn(() => of(initial));
  const update = vi.fn(() => result.asObservable());
  const creation = new Subject<MyPersonalSpace>();
  const create = vi.fn(() => creation.asObservable());
  const closed: Subject<unknown>[] = [];
  const open = vi.fn((...args: unknown[]) => {
    expect(args).toHaveLength(2);
    const result = new Subject<unknown>();
    closed.push(result);
    return { close: vi.fn(), afterClosed: () => result.asObservable() };
  });
  TestBed.configureTestingModule({
    providers: [
      { provide: SessionStore, useValue: session },
      { provide: PersonalSpaceApi, useValue: { get, update, create } },
      { provide: MatDialog, useValue: { open } },
    ],
  });
  TestBed.overrideComponent(PersonalSpaceComponent, {
    set: {
      template: '',
      providers: [WriteConflict, { provide: MatDialog, useValue: { open } }],
    },
  });
  const fixture = TestBed.createComponent(PersonalSpaceComponent);
  expect(fixture.debugElement.injector.get(MatDialog).open).toBe(open);
  expect(fixture.componentInstance.writeConflict).toBeInstanceOf(WriteConflict);
  fixture.detectChanges();
  fixture.detectChanges();
  return {
    fixture,
    component: fixture.componentInstance,
    result,
    get,
    update,
    create,
    creation,
    open,
    latest,
    closed,
    session,
  };
}

describe('Espacio personal: concurrencia', () => {
  it('preserves the rejected draft, prevents a second write and reads the new version on explicit reopen', () => {
    const { fixture, component, result, get, update, open, latest } = setup();
    component.begin();
    component.edit('Segundo');
    component.save();
    expect(update).toHaveBeenCalledWith('Segundo', 'v1');
    get.mockReturnValue(of(latest));
    result.error(new HttpErrorResponse({ status: 409 }));
    fixture.detectChanges();
    expect(component.activeDraft()?.nombre).toBe('Segundo');
    expect(component.activeDraft()?.version).toBe('v1');
    expect(component.writeConflict.blocked()).toBe(true);
    expect(open).toHaveBeenCalledTimes(1);
    component.save();
    expect(update).toHaveBeenCalledTimes(1);
    component.cancel();
    fixture.detectChanges();
    fixture.detectChanges();
    component.begin();
    expect(component.activeDraft()?.nombre).toBe('Primero');
    expect(component.activeDraft()?.version).toBe('v2');
    expect(component.writeConflict.blocked()).toBe(false);
  });
  it('shows the notice first and applies the selected edit with the current version', () => {
    const { fixture, component, result, get, update, latest, closed, open } = setup();
    component.begin();
    component.edit('Segundo');
    component.save();
    get.mockReturnValue(of(latest));
    result.error(new HttpErrorResponse({ status: 409 }));
    fixture.detectChanges();
    expect(open).toHaveBeenCalledTimes(1);
    expect(open.mock.calls[0][0]).toBe(OperationResultDialogComponent);
    closed[0].next('review');
    closed[0].complete();
    expect(open.mock.calls[1][0]).toBe(ConflictReviewDialogComponent);
    expect(update).toHaveBeenCalledTimes(1);
    const saved = { ...latest, espacio: { id: 'space', nombre: 'Segundo', version: 'v3' } };
    get.mockReturnValue(of(saved));
    update.mockReturnValueOnce(of(saved));
    closed[1].next(new Map([['nombre', ['Segundo']]]));
    closed[1].complete();
    fixture.detectChanges();
    expect(update).toHaveBeenCalledTimes(2);
    expect(update).toHaveBeenLastCalledWith('Segundo', 'v2');
    expect(component.activeDraft()).toBeNull();
    expect(component.state()?.data?.espacio?.nombre).toBe('Segundo');
    expect(component.writeConflict.blocked()).toBe(false);
  });
  it('keeps the existing successful save path', () => {
    const { fixture, component, result, get, update, open, latest } = setup();
    component.begin();
    component.edit('Primero');
    component.save();
    get.mockReturnValue(of(latest));
    result.next(latest);
    result.complete();
    fixture.detectChanges();
    expect(update).toHaveBeenCalledTimes(1);
    expect(component.activeDraft()).toBeNull();
    expect(component.activeNotice()?.error).toBe(false);
    expect(open).not.toHaveBeenCalled();
  });
});

describe('Espacio personal: creación simultánea', () => {
  it('shows the conflict notice first and applies the proposal without reopening the editor', () => {
    const { fixture, component, get, create, creation, update, open, latest, closed } = setup(true);
    component.begin();
    component.edit('Segundo');
    component.save();
    expect(create).toHaveBeenCalledWith('Segundo');
    get.mockReturnValue(of(latest));
    creation.error(new HttpErrorResponse({ status: 409 }));
    fixture.detectChanges();
    expect(open).toHaveBeenCalledTimes(1);
    expect(open.mock.calls[0][0]).toBe(OperationResultDialogComponent);
    expect(component.writeConflict.blocked()).toBe(true);
    component.save();
    expect(create).toHaveBeenCalledTimes(1);
    closed[0].next('review');
    closed[0].complete();
    expect(open.mock.calls[1][0]).toBe(ConflictReviewDialogComponent);
    expect(open.mock.calls[1][1]).toMatchObject({ data: { applySelection: true } });
    expect(update).not.toHaveBeenCalled();
    const saved = { ...latest, espacio: { id: 'space', nombre: 'Segundo', version: 'v3' } };
    const pending = new Subject<MyPersonalSpace>();
    update.mockReturnValueOnce(pending.asObservable());
    closed[1].next(new Map([['nombre', ['Segundo']]]));
    closed[1].complete();
    expect(update).toHaveBeenCalledWith('Segundo', 'v2');
    expect(component.writeConflict.editorPaused()).toBe(true);
    component.save();
    expect(update).toHaveBeenCalledTimes(1);
    get.mockReturnValue(of(saved));
    pending.next(saved);
    pending.complete();
    fixture.detectChanges();
    expect(component.activeDraft()).toBeNull();
    expect(component.state()?.data?.espacio?.nombre).toBe('Segundo');
    expect(component.writeConflict.blocked()).toBe(false);
    expect(create).toHaveBeenCalledTimes(1);
  });

  it('keeps the existing name without a second write when the current value is chosen', () => {
    const { fixture, component, get, create, creation, update, latest, closed } = setup(true);
    component.begin();
    component.edit('Segundo');
    component.save();
    get.mockReturnValue(of(latest));
    creation.error(new HttpErrorResponse({ status: 409 }));
    closed[0].next('review');
    closed[0].complete();
    closed[1].next(new Map([['nombre', ['Primero']]]));
    closed[1].complete();
    fixture.detectChanges();
    expect(component.activeDraft()).toBeNull();
    expect(component.state()?.data?.espacio?.nombre).toBe('Primero');
    expect(create).toHaveBeenCalledTimes(1);
    expect(update).not.toHaveBeenCalled();
  });

  it('shows the notice but skips the comparator and write when the names are identical', () => {
    const { fixture, component, get, create, creation, update, latest, open, closed } = setup(true);
    component.begin();
    component.edit('Primero');
    component.save();
    get.mockReturnValue(of(latest));
    creation.error(new HttpErrorResponse({ status: 409 }));
    closed[0].next('review');
    closed[0].complete();
    fixture.detectChanges();
    expect(component.activeDraft()).toBeNull();
    expect(open).toHaveBeenCalledTimes(1);
    expect(create).toHaveBeenCalledTimes(1);
    expect(update).not.toHaveBeenCalled();
  });

  it('keeps a canceled comparison blocked without losing the draft', () => {
    const { fixture, component, get, create, creation, update, latest, closed } = setup(true);
    component.begin();
    component.edit('Segundo');
    component.save();
    get.mockReturnValue(of(latest));
    creation.error(new HttpErrorResponse({ status: 409 }));
    closed[0].next('review');
    closed[0].complete();
    closed[1].next(null);
    closed[1].complete();
    fixture.detectChanges();
    expect(component.activeDraft()?.nombre).toBe('Segundo');
    expect(component.activeDraft()?.version).toBeNull();
    expect(component.writeConflict.blocked()).toBe(true);
    component.save();
    expect(create).toHaveBeenCalledTimes(1);
    expect(update).not.toHaveBeenCalled();
  });

  it('rejects recovery from a different owner even when a space and version exist', () => {
    const { fixture, component, get, create, creation, update, latest, closed, open } = setup(true);
    component.begin();
    component.edit('Segundo');
    component.save();
    get.mockReturnValue(of({ ...latest, usuarioId: 'another-user' }));
    creation.error(new HttpErrorResponse({ status: 409 }));
    closed[0].next('review');
    closed[0].complete();
    fixture.detectChanges();
    expect(component.activeDraft()?.version).toBeNull();
    expect(component.writeConflict.blocked()).toBe(true);
    expect(open.mock.calls[1][0]).toBe(OperationResultDialogComponent);
    component.save();
    expect(create).toHaveBeenCalledTimes(1);
    expect(update).not.toHaveBeenCalled();
  });

  it('asks for a new explicit decision after another version conflict during application', () => {
    const { component, get, create, creation, update, latest, closed, open } = setup(true);
    component.begin();
    component.edit('Segundo');
    component.save();
    get.mockReturnValue(of(latest));
    creation.error(new HttpErrorResponse({ status: 409 }));
    closed[0].next('review');
    closed[0].complete();
    const pending = new Subject<MyPersonalSpace>();
    update.mockReturnValueOnce(pending.asObservable());
    closed[1].next(new Map([['nombre', ['Segundo']]]));
    closed[1].complete();
    pending.error(new HttpErrorResponse({ status: 409 }));
    expect(open.mock.calls[2][0]).toBe(OperationResultDialogComponent);
    expect(component.writeConflict.blocked()).toBe(true);
    expect(component.activeDraft()?.nombre).toBe('Segundo');
    expect(create).toHaveBeenCalledTimes(1);
    expect(update).toHaveBeenCalledTimes(1);
    get.mockReturnValue(
      of({ ...latest, espacio: { id: 'space', nombre: 'Tercero', version: 'v3' } }),
    );
    closed[2].next('review');
    closed[2].complete();
    expect(open.mock.calls[3][0]).toBe(ConflictReviewDialogComponent);
    expect(update).toHaveBeenCalledTimes(1);
  });

  it('never applies a selection from an obsolete session', () => {
    const { component, get, creation, update, latest, closed, session } = setup(true);
    component.begin();
    component.edit('Segundo');
    component.save();
    get.mockReturnValue(of(latest));
    creation.error(new HttpErrorResponse({ status: 409 }));
    closed[0].next('review');
    closed[0].complete();
    session.tokens.set({ userId: 'another-user' });
    closed[1].next(new Map([['nombre', ['Segundo']]]));
    closed[1].complete();
    expect(update).not.toHaveBeenCalled();
  });
});
