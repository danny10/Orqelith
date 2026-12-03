import { TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import {
  ActivatedRouteSnapshot,
  Router,
  RouterStateSnapshot,
  provideRouter,
} from '@angular/router';
import { describe, expect, it } from 'vitest';
import { SessionStore } from '../auth/session.store';
import { Roles } from '../auth/roles';
import { roleGuard } from './role.guard';

describe('Role navigation contract', () => {
  it.each(Object.values(Roles))('allows only an explicitly listed role: %s', (role) => {
    const roles = signal<string[]>([role]);
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: SessionStore, useValue: { roles } }],
    });
    const route = new ActivatedRouteSnapshot();
    route.data = { roles: [role] };
    const run = () =>
      TestBed.runInInjectionContext(() => roleGuard(route, {} as RouterStateSnapshot));
    expect(run()).toBe(true);
    roles.set(['unknown-role']);
    expect(run()).toEqual(TestBed.inject(Router).parseUrl('/403'));
  });
});
