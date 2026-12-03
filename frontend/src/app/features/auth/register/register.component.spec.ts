import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Subject } from 'rxjs';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { AuthService } from '../../../core/auth/auth.service';
import { NotificationService } from '../../../shared/ui/notification.service';
import { RegisterComponent } from './register.component';

function setup() {
  const response = new Subject<void>();
  const register = vi.fn(() => response.asObservable());
  const success = vi.fn();
  TestBed.configureTestingModule({
    providers: [
      provideRouter([]),
      { provide: AuthService, useValue: { register } },
      { provide: NotificationService, useValue: { success } },
    ],
  });
  const fixture = TestBed.createComponent(RegisterComponent);
  fixture.detectChanges();
  const component = fixture.componentInstance;
  const fill = () =>
    component.form.setValue({
      nombreCompleto: 'Synthetic User',
      email: 'user@example.test',
      password: 'Synthetic-password',
    });
  return { fixture, component, response, register, success, fill };
}
afterEach(() => TestBed.resetTestingModule());
describe('Register component', () => {
  it('validates fields, prevents duplicate submissions and reports successful registration', () => {
    const s = setup();
    s.component.submit();
    expect(s.register).not.toHaveBeenCalled();
    expect(s.component.form.controls.email.touched).toBe(true);
    s.fill();
    s.component.submit();
    s.component.submit();
    expect(s.register).toHaveBeenCalledTimes(1);
    expect(s.component.pending()).toBe(true);
    s.response.next();
    s.response.complete();
    s.fixture.detectChanges();
    expect(s.component.pending()).toBe(false);
    expect(s.success).toHaveBeenCalledTimes(1);
    expect(s.fixture.nativeElement.textContent).toContain('Usuario registrado');
  });
  it('returns a generic error without exposing server details', () => {
    const s = setup();
    s.fill();
    s.component.submit();
    s.response.error(new Error('internal synthetic detail'));
    s.fixture.detectChanges();
    expect(s.component.pending()).toBe(false);
    expect(s.component.done()).toBe(false);
    expect(s.fixture.nativeElement.textContent).toContain('No fue posible registrar');
    expect(s.fixture.nativeElement.textContent).not.toContain('internal synthetic detail');
  });
  it('cancels its subscription when the page is destroyed', () => {
    const s = setup();
    s.fill();
    s.component.submit();
    s.fixture.destroy();
    s.response.next();
    s.response.complete();
    expect(s.success).not.toHaveBeenCalled();
  });
});
