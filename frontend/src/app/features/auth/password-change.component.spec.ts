import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { signal } from '@angular/core';
import { Subject } from 'rxjs';
import { describe, expect, it, vi } from 'vitest';
import { AuthService } from '../../core/auth/auth.service';
import { RefreshService } from '../../core/auth/refresh.service';
import { NotificationService } from '../../shared/ui/notification.service';
import { PasswordChangeComponent } from './password-change.component';

describe('Password change component characterization', () => {
  it('requires a different matching password, prevents duplicate submission and clears credentials on success', () => {
    const response = new Subject<void>();
    const changePassword = vi.fn(() => response.asObservable());
    const renew = vi.fn();
    const success = vi.fn();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        {
          provide: AuthService,
          useValue: {
            changePassword,
            session: { passwordChangeRequired: signal(true), isNearExpiry: () => false },
          },
        },
        { provide: RefreshService, useValue: { renew } },
        { provide: NotificationService, useValue: { success } },
      ],
    });
    TestBed.overrideComponent(PasswordChangeComponent, { set: { template: '' } });
    const fixture = TestBed.createComponent(PasswordChangeComponent);
    const component = fixture.componentInstance;
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    component.current = 'Synthetic-old-123';
    component.password = component.confirmation = component.current;
    component.submit();
    expect(changePassword).not.toHaveBeenCalled();
    component.password = component.confirmation = 'Synthetic-new-456';
    component.submit();
    component.submit();
    expect(changePassword).toHaveBeenCalledTimes(1);
    expect(renew).not.toHaveBeenCalled();
    response.next();
    response.complete();
    expect(component.current).toBe('');
    expect(component.password).toBeNull();
    expect(component.confirmation).toBeNull();
    expect(component.pending()).toBe(false);
    expect(navigate).toHaveBeenCalledWith('/auth/login', { replaceUrl: true });
    expect(success).toHaveBeenCalledTimes(1);
  });
});
