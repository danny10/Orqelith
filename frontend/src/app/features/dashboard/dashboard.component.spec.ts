import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { afterEach, describe, expect, it } from 'vitest';
import { Roles } from '../../core/auth/roles';
import { SessionStore } from '../../core/auth/session.store';
import { DashboardComponent } from './dashboard.component';
afterEach(() => TestBed.resetTestingModule());
describe('Dashboard', () => {
  it('shows the current organization and does not fabricate financial KPIs', () => {
    const session = {
      organizationName: signal('Empresa A'),
      organizationRole: signal<string | null>(Roles.operator),
      roles: signal<string[]>([Roles.operator]),
      email: signal('actor@example.test'),
    };
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: SessionStore, useValue: session }],
    });
    const f = TestBed.createComponent(DashboardComponent);
    f.detectChanges();
    expect(f.nativeElement.textContent).toContain('Empresa A');
    expect(f.nativeElement.textContent).toContain('Operador');
    expect(f.nativeElement.textContent).toContain('No mostramos cifras inventadas');
    session.organizationName.set('Empresa B');
    f.detectChanges();
    expect(f.nativeElement.textContent).toContain('Empresa B');
    expect(f.nativeElement.textContent).not.toContain('Empresa A');
  });
});
