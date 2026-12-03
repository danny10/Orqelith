import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Subject } from 'rxjs';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { AuthService } from '../../core/auth/auth.service';
import { NotificationService } from '../../shared/ui/notification.service';
import { ConfirmEmailComponent } from './confirm-email.component';

function setup() {
  const result = new Subject<void>();
  const confirmEmail = vi.fn(() => result.asObservable());
  const notifications = { success: vi.fn(), error: vi.fn() };
  TestBed.configureTestingModule({
    providers: [
      provideRouter([]),
      { provide: AuthService, useValue: { confirmEmail } },
      { provide: NotificationService, useValue: notifications },
    ],
  });
  TestBed.overrideComponent(ConfirmEmailComponent, { set: { template: '' } });
  const fixture = TestBed.createComponent(ConfirmEmailComponent);
  return { fixture, component: fixture.componentInstance, result, confirmEmail, notifications };
}
afterEach(() => TestBed.resetTestingModule());
describe('Email confirmation', () => {
  it('validates input, prevents duplicate requests and allows retry after error', () => {
    const s = setup();
    s.component.submit();
    expect(s.confirmEmail).not.toHaveBeenCalled();
    s.component.form.setValue({ usuarioId: 'synthetic-id', token: 'synthetic-token' });
    s.component.submit();
    s.component.submit();
    expect(s.confirmEmail).toHaveBeenCalledTimes(1);
    expect(s.component.pending()).toBe(true);
    s.result.error(new Error('synthetic error'));
    expect(s.notifications.error).toHaveBeenCalledTimes(1);
    expect(s.component.pending()).toBe(false);
  });
  it('does not notify after leaving the page', () => {
    const s = setup();
    s.component.form.setValue({ usuarioId: 'synthetic-id', token: 'synthetic-token' });
    s.component.submit();
    s.fixture.destroy();
    s.result.next();
    s.result.complete();
    expect(s.notifications.success).not.toHaveBeenCalled();
  });
});
