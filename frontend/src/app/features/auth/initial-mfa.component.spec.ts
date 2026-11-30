import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { of, Subject, throwError } from 'rxjs';
import { describe, expect, it, vi } from 'vitest';
import { AuthService } from '../../core/auth/auth.service';
import { RefreshService } from '../../core/auth/refresh.service';
import { NotificationService } from '../../shared/ui/notification.service';
import { InitialMfaComponent } from './initial-mfa.component';

function setup() {
  const auth = {
    session: { isNearExpiry: vi.fn(() => false) },
    setupMfa: vi.fn<AuthService['setupMfa']>(() => of({ secret: 'TESTSECRET' })),
    changeMfa: vi.fn<AuthService['changeMfa']>(() => of(void 0)),
    logout: vi.fn(() => of(void 0)),
  };
  const router = { navigateByUrl: vi.fn() };
  const notifications = { success: vi.fn() };
  const refresh = { renew: vi.fn(() => of(null)) };
  TestBed.configureTestingModule({
    providers: [
      { provide: AuthService, useValue: auth },
      { provide: RefreshService, useValue: refresh },
      { provide: Router, useValue: router },
      { provide: NotificationService, useValue: notifications },
    ],
  });
  const fixture = TestBed.createComponent(InitialMfaComponent);
  fixture.detectChanges();
  return { fixture, component: fixture.componentInstance, auth, router, notifications, refresh };
}

describe('InitialMfaComponent', () => {
  it('requires a password and reveals the key only after the service succeeds', () => {
    const { component, auth, router } = setup();
    component.setup();
    expect(auth.setupMfa).not.toHaveBeenCalled();
    component.passwordForm.controls.password.setValue('SyntheticPassword!1');
    component.setup();
    expect(auth.setupMfa).toHaveBeenCalledWith('SyntheticPassword!1');
    expect(component.secret()).toBe('TESTSECRET');
    expect(component.passwordForm.controls.password.value).toBe('');
    expect(router.navigateByUrl).not.toHaveBeenCalled();
  });

  it('keeps setup open when the server rejects the code', () => {
    const { component, auth, router } = setup();
    component.passwordForm.controls.password.setValue('SyntheticPassword!1');
    component.setup();
    const error = new HttpErrorResponse({ status: 401, error: { detail: 'Código inválido.' } });
    auth.changeMfa.mockReturnValueOnce(throwError(() => error));
    component.codeForm.controls.code.setValue('123456');
    component.enable();
    expect(component.error()).toBe('Código inválido.');
    expect(component.secret()).toBe('TESTSECRET');
    expect(component.codeForm.controls.code.value).toBe('');
    expect(router.navigateByUrl).not.toHaveBeenCalled();
  });

  it('rejects incomplete codes and requires a new login after successful activation', () => {
    const { component, auth, router, notifications } = setup();
    component.passwordForm.controls.password.setValue('SyntheticPassword!1');
    component.setup();
    component.codeForm.controls.code.setValue('123');
    component.enable();
    expect(auth.changeMfa).not.toHaveBeenCalled();
    component.codeForm.controls.code.setValue('123456');
    component.enable();
    expect(auth.changeMfa).toHaveBeenCalledWith(true, '123456');
    expect(component.secret()).toBe('');
    expect(notifications.success).toHaveBeenCalled();
    expect(router.navigateByUrl).toHaveBeenCalledWith('/auth/login', { replaceUrl: true });
  });

  it('prevents duplicate setup and clears sensitive inputs when destroyed', () => {
    const { component, auth, fixture } = setup();
    const response = new Subject<{ secret: string }>();
    auth.setupMfa.mockReturnValueOnce(response);
    component.passwordForm.controls.password.setValue('SyntheticPassword!1');
    component.setup();
    component.setup();
    expect(auth.setupMfa).toHaveBeenCalledTimes(1);
    response.next({ secret: 'TESTSECRET' });
    response.complete();
    fixture.destroy();
    expect(component.secret()).toBe('');
    expect(component.passwordForm.controls.password.value).toBe('');
  });

  it('renews a near-expiry session before requesting the MFA key', () => {
    const { component, auth, refresh } = setup();
    auth.session.isNearExpiry.mockReturnValue(true);
    component.passwordForm.controls.password.setValue('SyntheticPassword!1');
    component.setup();
    expect(refresh.renew).toHaveBeenCalledTimes(1);
    expect(auth.setupMfa).toHaveBeenCalledTimes(1);
    expect(component.secret()).toBe('TESTSECRET');
  });

  it('permits logout without activating MFA', () => {
    const { component, auth, router } = setup();
    component.logout();
    expect(auth.logout).toHaveBeenCalledTimes(1);
    expect(auth.changeMfa).not.toHaveBeenCalled();
    expect(router.navigateByUrl).toHaveBeenCalledWith('/auth/login', { replaceUrl: true });
  });
});
