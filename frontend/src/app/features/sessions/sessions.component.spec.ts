import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { Router } from '@angular/router';
import { of, Subject, throwError } from 'rxjs';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { AuthService } from '../../core/auth/auth.service';
import { NotificationService } from '../../shared/ui/notification.service';
import { SessionsComponent } from './sessions.component';

const current = {
  sesionId: 'CURRENT',
  fechaCreacionUtc: '2026-12-01T12:00:00Z',
  expiraUtc: '2026-12-01T20:00:00Z',
};
const other = { ...current, sesionId: 'other' };
function setup(render = false) {
  const close = new Subject<boolean>();
  const open = vi.fn(() => ({ afterClosed: () => close }));
  const revokeSession = vi.fn(() => of(undefined));
  const logoutAll = vi.fn(() => of(undefined));
  const clear = vi.fn();
  const sessions = vi.fn(() =>
    of({
      pagina: 1,
      tamanoPagina: 10,
      totalRegistros: 2,
      totalPaginas: 1,
      registros: [current, other],
    }),
  );
  const navigateByUrl = vi.fn();
  const notifications = { success: vi.fn(), error: vi.fn() };
  TestBed.configureTestingModule({
    providers: [
      {
        provide: AuthService,
        useValue: {
          sessions,
          revokeSession,
          logoutAll,
          session: { loggedIn: () => true, sessionId: 'current', clear },
        },
      },
      { provide: MatDialog, useValue: { open } },
      { provide: Router, useValue: { navigateByUrl } },
      { provide: NotificationService, useValue: notifications },
    ],
  });
  if (!render) TestBed.overrideComponent(SessionsComponent, { set: { template: '' } });
  const fixture = TestBed.createComponent(SessionsComponent);
  fixture.detectChanges();
  return {
    fixture,
    component: fixture.componentInstance,
    close,
    open,
    revokeSession,
    logoutAll,
    clear,
    sessions,
    navigateByUrl,
    notifications,
  };
}
afterEach(() => TestBed.resetTestingModule());
describe('Session operations', () => {
  it('opens one confirmation and never revokes after cancellation', () => {
    const s = setup();
    s.component.revoke(other);
    s.component.revokeAll();
    expect(s.open).toHaveBeenCalledTimes(1);
    s.close.next(false);
    expect(s.revokeSession).not.toHaveBeenCalled();
    expect(s.logoutAll).not.toHaveBeenCalled();
    expect(s.component.pending()).toBe(false);
  });
  it('revokes the other device without clearing the current session', () => {
    const s = setup();
    s.component.revoke(other);
    s.close.next(true);
    expect(s.revokeSession).toHaveBeenCalledWith('other');
    expect(s.clear).not.toHaveBeenCalled();
    expect(s.sessions).toHaveBeenCalledTimes(2);
    expect(s.component.pending()).toBe(false);
  });
  it('clears and redirects only when the current session is revoked', () => {
    const s = setup();
    s.component.revoke(current);
    s.close.next(true);
    expect(s.clear).toHaveBeenCalledTimes(1);
    expect(s.navigateByUrl).toHaveBeenCalledWith('/auth/login');
  });
  it('keeps session and unlocks controls after server failure', () => {
    const s = setup();
    s.revokeSession.mockReturnValue(throwError(() => new Error('synthetic failure')));
    s.component.revoke(current);
    s.close.next(true);
    expect(s.clear).not.toHaveBeenCalled();
    expect(s.navigateByUrl).not.toHaveBeenCalled();
    expect(s.notifications.error).toHaveBeenCalled();
    expect(s.component.pending()).toBe(false);
  });
});

it('renders native table rows with separate revoke actions and a keyboard sortable header', () => {
  const s = setup(true);
  const root = s.fixture.nativeElement as HTMLElement;
  expect(root.querySelectorAll('table tbody tr')).toHaveLength(2);
  expect(root.querySelectorAll('table thead th[scope="col"]')).toHaveLength(4);
  const sort = root.querySelector<HTMLButtonElement>('th[aria-sort] button')!;
  sort.click();
  expect(s.sessions).toHaveBeenLastCalledWith(1, s.component.pageSize(), 'fechaCreacionUtc', 'asc');
});
