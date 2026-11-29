import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { describe, expect, it, vi } from 'vitest';
import { Subject } from 'rxjs';
import { SessionStore } from '../../core/auth/session.store';
import { OperationResultDialogComponent } from './operation-result-dialog.component';
import { isWriteConflict, WriteConflict } from './write-conflict';
import { planMerge } from './concurrency-merge';

@Component({
  selector: 'app-conflict-test',
  standalone: true,
  template: '',
  providers: [WriteConflict],
})
class ConflictHostComponent {
  readonly conflict = inject(WriteConflict);
}

function create() {
  const session = {
    tokens: signal({ userId: 'user' }),
    sessionId: 'session',
    contextId: signal('context-a'),
    organizationId: signal('org-a'),
    contextChanging: signal(false),
  };
  const close = vi.fn();
  const closed = new Subject<boolean | 'review'>();
  const open = vi.fn(() => ({ close, afterClosed: () => closed.asObservable() }));
  TestBed.configureTestingModule({
    providers: [
      { provide: SessionStore, useValue: session },
      { provide: MatDialog, useValue: { open } },
    ],
  });
  const fixture = TestBed.createComponent(ConflictHostComponent);
  fixture.detectChanges();
  return { fixture, conflict: fixture.componentInstance.conflict, session, open, close, closed };
}

const rejection = () =>
  new HttpErrorResponse({ status: 409, error: { detail: 'El registro cambió.' } });

describe('WriteConflict', () => {
  it.each([0, 400, 401, 403, 404, 422, 429, 500])(
    'does not classify HTTP %i as a conflict',
    (status) => {
      expect(isWriteConflict(new HttpErrorResponse({ status }))).toBe(false);
    },
  );
  it('blocks only the rejected draft and presents the existing corporate modal', () => {
    const { conflict, open } = create();
    expect(conflict.report(rejection(), true)).toBe(true);
    expect(conflict.blocked()).toBe(true);
    expect(open).toHaveBeenCalledWith(
      OperationResultDialogComponent,
      expect.objectContaining({
        panelClass: 'orq-confirm-dialog',
        data: expect.objectContaining({
          success: false,
          description: expect.stringContaining('El registro cambió.'),
        }),
      }),
    );
    conflict.reset();
    expect(conflict.blocked()).toBe(false);
  });
  it('does not block an unrelated action after a conflict without a draft', () => {
    const { conflict, open } = create();
    expect(conflict.report(new HttpErrorResponse({ status: 403 }), true)).toBe(false);
    expect(open).not.toHaveBeenCalled();
    expect(conflict.report(rejection(), false)).toBe(true);
    expect(conflict.blocked()).toBe(false);
  });
  it('isolates context changes and refuses to show a conflict during a transition', () => {
    const { conflict, session, open } = create();
    const key = conflict.contextKey();
    expect(conflict.isCurrent(key)).toBe(true);
    session.contextChanging.set(true);
    expect(conflict.isCurrent(key)).toBe(false);
    conflict.report(rejection(), true);
    expect(open).not.toHaveBeenCalled();
    session.contextChanging.set(false);
    session.contextId.set('context-b');
    expect(conflict.isCurrent(key)).toBe(false);
  });
  it('keeps the fallback hidden while the conflict modal is open and invokes review once', () => {
    const { conflict, closed } = create();
    const review = vi.fn();
    conflict.report(rejection(), true, undefined, review);
    expect(conflict.presenting()).toBe(true);
    closed.next('review');
    closed.complete();
    expect(conflict.presenting()).toBe(false);
    expect(conflict.blocked()).toBe(true);
    expect(review).toHaveBeenCalledTimes(1);
  });
  it('closes the result dialog when its component is destroyed', () => {
    const { conflict, fixture, close } = create();
    conflict.report(rejection(), true);
    fixture.destroy();
    expect(close).toHaveBeenCalledTimes(1);
  });
});

describe('Ciclo de recuperación de conflictos', () => {
  it('waits for the editor to finish closing before opening the conflict modal', () => {
    const { conflict, open, closed } = create();
    let afterClose: (() => void) | undefined;
    conflict.attachEditor((next) => {
      afterClose = next;
    });
    const review = vi.fn();
    conflict.report(rejection(), true, undefined, review);
    expect(conflict.editorPaused()).toBe(true);
    expect(open).not.toHaveBeenCalled();
    afterClose?.();
    expect(open).toHaveBeenCalledTimes(1);
    closed.next(false);
    closed.complete();
    expect(conflict.editorPaused()).toBe(false);
    expect(conflict.blocked()).toBe(true);
    expect(review).not.toHaveBeenCalled();
  });
  it('does not show a warning or open an editor for an operation already completed', () => {
    const { conflict, open, closed } = create();
    conflict.prepare(() =>
      conflict.inform('Operación ya realizada', 'Sin cambios pendientes.', true),
    );
    expect(conflict.blocked()).toBe(false);
    expect(open).toHaveBeenCalledTimes(1);
    expect(open).toHaveBeenCalledWith(
      OperationResultDialogComponent,
      expect.objectContaining({
        data: expect.objectContaining({ title: 'Operación ya realizada', success: true }),
      }),
    );
    closed.next(true);
    closed.complete();
    expect(conflict.presenting()).toBe(false);
    expect(conflict.editorPaused()).toBe(false);
  });
  it('ignores the old editor close callback after a reset in the same context', () => {
    const { conflict, open } = create();
    let afterClose: (() => void) | undefined;
    conflict.attachEditor((next) => {
      afterClose = next;
    });
    conflict.report(rejection(), true);
    conflict.reset();
    afterClose?.();
    expect(open).not.toHaveBeenCalled();
    expect(conflict.blocked()).toBe(false);
  });
});

describe('Operaciones sin decisiones pendientes', () => {
  it('merges compatible fields without displaying a redundant comparator', () => {
    const { conflict, open } = create();
    const received = vi.fn();
    conflict.prepare(() =>
      conflict
        .review(
          planMerge<string>([
            {
              key: 'name',
              label: 'Nombre',
              original: ['Original'],
              draft: ['Borrador'],
              current: ['Original'],
            },
            { key: 'phone', label: 'Teléfono', original: ['1'], draft: ['1'], current: ['2'] },
          ]),
        )
        .subscribe(received),
    );
    expect(open).not.toHaveBeenCalled();
    expect(received).toHaveBeenCalledWith(
      new Map([
        ['name', ['Borrador']],
        ['phone', ['2']],
      ]),
    );
    expect(conflict.blocked()).toBe(true);
  });
  it('refreshes a terminal outcome only when its modal closes', () => {
    const { conflict, closed } = create();
    const refresh = vi.fn();
    conflict.inform('Operación ya realizada', 'Sin cambios pendientes.', true, refresh);
    expect(refresh).not.toHaveBeenCalled();
    closed.next(true);
    closed.complete();
    expect(refresh).toHaveBeenCalledTimes(1);
  });
});
