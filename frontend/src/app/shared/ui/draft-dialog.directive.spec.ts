import { Component, inject, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { Subject } from 'rxjs';
import { describe, expect, it, vi } from 'vitest';
import { SessionStore } from '../../core/auth/session.store';
import { DraftDialogDirective } from './draft-dialog.directive';
import { WriteConflict } from './write-conflict';

@Component({
  selector: 'app-draft-dialog-test',
  standalone: true,
  imports: [DraftDialogDirective],
  providers: [WriteConflict],
  template: `<ng-template [orqDraftDialog]="editing()" (dismissed)="dismissed()">Borrador</ng-template>`,
})
class DraftHostComponent {
  readonly editing = signal(true);
  readonly conflict = inject(WriteConflict);
  readonly dismissed = vi.fn();
}

function setup() {
  const dialogs: { close: ReturnType<typeof vi.fn>; closed: Subject<unknown> }[] = [];
  const open = vi.fn(() => {
    const closed = new Subject<unknown>();
    const close = vi.fn();
    dialogs.push({ closed, close });
    return { close, afterClosed: () => closed.asObservable() };
  });
  const session = {
    tokens: signal({ userId: 'user' }),
    sessionId: 'session',
    contextId: signal('ctx'),
    organizationId: signal('org'),
    contextChanging: signal(false),
  };
  TestBed.configureTestingModule({ providers: [{ provide: SessionStore, useValue: session }] });
  TestBed.overrideComponent(DraftHostComponent, {
    set: { providers: [WriteConflict, { provide: MatDialog, useValue: { open } }] },
  });
  const fixture = TestBed.createComponent(DraftHostComponent);
  fixture.detectChanges();
  fixture.detectChanges();
  return { fixture, host: fixture.componentInstance, dialogs, open };
}

describe('Presentación exclusiva del editor y del conflicto', () => {
  it('suspends without dismissing the draft and reopens only after closing the warning', () => {
    const { fixture, host, dialogs, open } = setup();
    expect(open).toHaveBeenCalledTimes(1);
    host.conflict.reject('La unidad cambió.', true, vi.fn());
    expect(dialogs[0].close).toHaveBeenCalledTimes(1);
    expect(open).toHaveBeenCalledTimes(1);
    expect(host.dismissed).not.toHaveBeenCalled();
    dialogs[0].closed.next(undefined);
    dialogs[0].closed.complete();
    expect(open).toHaveBeenCalledTimes(2);
    fixture.detectChanges();
    expect(open).toHaveBeenCalledTimes(2);
    dialogs[1].closed.next(false);
    dialogs[1].closed.complete();
    fixture.detectChanges();
    expect(open).toHaveBeenCalledTimes(3);
    expect(host.conflict.blocked()).toBe(true);
    expect(host.dismissed).not.toHaveBeenCalled();
    dialogs[2].closed.next(undefined);
    dialogs[2].closed.complete();
    expect(host.dismissed).toHaveBeenCalledTimes(1);
  });
});
