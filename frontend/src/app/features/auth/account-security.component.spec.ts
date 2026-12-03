import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { of, Subject } from 'rxjs';
import { describe, expect, it, vi } from 'vitest';
import { Roles } from '../../core/auth/roles';
import { AuthService } from '../../core/auth/auth.service';
import { NotificationService } from '../../shared/ui/notification.service';
import { ProfileService } from '../profile/profile.service';
import { AccountSecurityComponent } from './account-security.component';

function setup(global: boolean) {
  const recovery = new Subject<{ codigos: string[] }>();
  const generate = vi.fn(() => recovery.asObservable());
  const changeMfa = vi.fn(() => of(undefined));
  TestBed.configureTestingModule({
    providers: [
      { provide: AuthService, useValue: { generateMfaRecoveryCodes: generate, changeMfa } },
      {
        provide: ProfileService,
        useValue: {
          getMe: () =>
            of({
              roles: global ? [Roles.globalAdmin] : [Roles.operator],
              mfaHabilitado: true,
              emailConfirmado: true,
            }),
        },
      },
      { provide: NotificationService, useValue: { success: vi.fn(), error: vi.fn() } },
      { provide: Router, useValue: { navigateByUrl: vi.fn() } },
    ],
  });
  TestBed.overrideComponent(AccountSecurityComponent, { set: { template: '' } });
  const fixture = TestBed.createComponent(AccountSecurityComponent);
  const component = fixture.componentInstance;
  return { component, generate, changeMfa, recovery };
}

describe('AccountSecurityComponent', () => {
  it('refuses to disable MFA for global administrators', () => {
    const { component, changeMfa } = setup(true);
    component.password = 'Synthetic!123';
    component.code = '123456';
    component.disable();
    expect(changeMfa).not.toHaveBeenCalled();
  });
  it('rejects invalid codes, prevents duplicate requests and clears submitted credentials', () => {
    const { component, generate, recovery } = setup(false);
    component.recoveryPassword = 'Synthetic!123';
    component.recoveryCode = 'abcdef';
    component.generateRecoveryCodes();
    expect(generate).not.toHaveBeenCalled();
    component.recoveryCode = '123456';
    component.generateRecoveryCodes();
    component.generateRecoveryCodes();
    expect(generate).toHaveBeenCalledTimes(1);
    recovery.next({ codigos: ['synthetic-recovery'] });
    recovery.complete();
    expect(component.recoveryCodes()).toEqual(['synthetic-recovery']);
    expect(component.recoveryPassword).toBe('');
    expect(component.recoveryCode).toBe('');
    expect(component.pending()).toBe(false);
  });
});
