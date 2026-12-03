import { TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { provideRouter, Router } from '@angular/router';
import { signal } from '@angular/core';
import { Subject } from 'rxjs';
import { describe, expect, it, vi } from 'vitest';
import { AuthService } from '../../../core/auth/auth.service';
import type { AuthTokens } from '../../../core/api/contracts';
import { LoginComponent } from './login.component';

function setup() {
  const response = new Subject<AuthTokens>();
  const login = vi.fn(() => response.asObservable());
  const session = {
    passwordChangeRequired: signal(false),
    globalMfaRequired: signal(false),
    personalAccount: signal(false),
    organizationId: signal<string | null>(null),
    roles: signal<string[]>([]),
  };
  TestBed.configureTestingModule({
    providers: [provideRouter([]), { provide: AuthService, useValue: { login, session } }],
  });
  TestBed.overrideComponent(LoginComponent, { set: { template: '' } });
  const fixture = TestBed.createComponent(LoginComponent);
  const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
  return { component: fixture.componentInstance, response, login, navigate };
}
describe('Login component characterization', () => {
  it('blocks invalid and duplicate submissions, and requires the MFA challenge', () => {
    const { component, response, login } = setup();
    component.submit();
    expect(login).not.toHaveBeenCalled();
    component.form.setValue({
      email: 'test@example.test',
      password: 'Synthetic-password-123',
      codigoMfa: '',
    });
    component.submit();
    component.submit();
    expect(login).toHaveBeenCalledTimes(1);
    expect(login).toHaveBeenCalledWith({
      email: 'test@example.test',
      password: 'Synthetic-password-123',
      codigoMfa: null,
    });
    response.error(new HttpErrorResponse({ status: 401, error: { code: 'MFA_REQUIRED' } }));
    expect(component.mfaRequired()).toBe(true);
    expect(component.pending()).toBe(false);
    expect(component.form.controls.codigoMfa.invalid).toBe(true);
    component.form.controls.codigoMfa.setValue('abcdef0123456789abcdef0123456789');
    expect(component.form.controls.codigoMfa.valid).toBe(true);
    component.cancelMfa();
    expect(component.mfaRequired()).toBe(false);
    expect(component.form.controls.password.value).toBe('');
  });
});
