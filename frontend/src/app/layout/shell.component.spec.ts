import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of, Subject } from 'rxjs';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { AuthService } from '../core/auth/auth.service';
import { ContextNavigationService } from '../core/auth/context-navigation.service';
import { Roles } from '../core/auth/roles';
import { ThemeStore } from '../core/config/theme.store';
import { OrganizationApi } from '../core/api/organization.api';
import { ShellComponent } from './shell.component';

function setup() {
  const session = {
    personalAccount: signal(false),
    organizationId: signal<string | null>(null),
    organizationName: signal<string | null>(null),
    roles: signal<string[]>([Roles.globalAdmin]),
    tokens: signal(null),
    contextChanging: signal(false),
    email: signal('actor@example.test'),
  };
  const response = new Subject<void>();
  const change = vi.fn(() => response.asObservable());
  const logout = vi.fn(() => of(undefined));
  TestBed.configureTestingModule({
    providers: [
      provideRouter([]),
      { provide: AuthService, useValue: { session, logout } },
      { provide: ThemeStore, useValue: { dark: signal(false), toggle: vi.fn() } },
      { provide: ContextNavigationService, useValue: { change } },
      { provide: OrganizationApi, useValue: { mine: vi.fn(() => of({ totalRegistros: 2 })) } },
    ],
  });
  const fixture = TestBed.createComponent(ShellComponent);
  fixture.detectChanges();
  const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
  return {
    fixture,
    component: fixture.componentInstance,
    session,
    response,
    change,
    logout,
    navigate,
  };
}
afterEach(() => TestBed.resetTestingModule());
describe('Shell navigation', () => {
  it('locks company navigation without context and enables it when selected', () => {
    const s = setup();
    const nav = s.fixture.nativeElement.querySelector('nav') as HTMLElement;
    expect(nav.querySelector('a[href="/dashboard"]')).toBeNull();
    expect(nav.querySelector('[aria-disabled="true"]')).not.toBeNull();
    s.session.organizationId.set('org');
    s.fixture.detectChanges();
    expect(nav.querySelector('a[href="/dashboard"]')).not.toBeNull();
    s.session.contextChanging.set(true);
    s.fixture.detectChanges();
    expect(nav.querySelector('a[href="/dashboard"]')).toBeNull();
  });
  it('closes the mobile menu when navigating or pressing Escape', () => {
    const s = setup();
    const el = s.fixture.nativeElement as HTMLElement;
    const sidebar = el.querySelector('aside') as HTMLElement;
    s.component.toggleMenu(sidebar);
    expect(s.component.menuOpen()).toBe(true);
    const escape = new Event('keydown', { cancelable: true });
    s.component.closeMenu(escape);
    expect(s.component.menuOpen()).toBe(false);
    expect(escape.defaultPrevented).toBe(true);
    s.component.toggleMenu(sidebar);
    s.component.navigateFromMenu(el.querySelector('main') as HTMLElement);
    expect(s.component.menuOpen()).toBe(false);
  });
  it('does not leave while context is changing, and navigates after completion', () => {
    const s = setup();
    s.session.contextChanging.set(true);
    s.component.leave();
    expect(s.change).not.toHaveBeenCalled();
    s.session.contextChanging.set(false);
    s.component.leave();
    expect(s.change).toHaveBeenCalledWith(null);
    s.response.next();
    expect(s.navigate).toHaveBeenCalledWith('/organizaciones');
  });
});
