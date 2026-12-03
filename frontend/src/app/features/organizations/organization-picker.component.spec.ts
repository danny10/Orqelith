import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of, Subject, throwError } from 'rxjs';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { OrganizationApi } from '../../core/api/organization.api';
import { Organization } from '../../core/api/contracts';
import { AuthService } from '../../core/auth/auth.service';
import { SessionStore } from '../../core/auth/session.store';
import { ContextNavigationService } from '../../core/auth/context-navigation.service';
import { Roles } from '../../core/auth/roles';
import { OrganizationPickerComponent } from './organization-picker.component';

const org: Organization = {
  organizacionId: 'org',
  nombre: 'Synthetic',
  rol: Roles.operator,
  permisos: [],
};
const result = {
  pagina: 1,
  tamanoPagina: 20,
  totalRegistros: 1,
  totalPaginas: 1,
  registros: [org],
};
function setup(render = false) {
  const mine = vi.fn(() => of(result));
  const all = vi.fn();
  const response = new Subject<unknown>();
  const change = vi.fn(() => response);
  const navigateByUrl = vi.fn();
  TestBed.configureTestingModule({
    providers: [
      { provide: OrganizationApi, useValue: { mine, all } },
      { provide: AuthService, useValue: {} },
      { provide: SessionStore, useValue: { roles: () => [Roles.operator], loggedIn: () => true } },
      { provide: ContextNavigationService, useValue: { change } },
      ...(render ? [provideRouter([])] : [{ provide: Router, useValue: { navigateByUrl } }]),
    ],
  });
  if (!render) TestBed.overrideComponent(OrganizationPickerComponent, { set: { template: '' } });
  const fixture = TestBed.createComponent(OrganizationPickerComponent);
  fixture.detectChanges();
  return {
    fixture,
    component: fixture.componentInstance,
    mine,
    all,
    response,
    change,
    navigateByUrl,
  };
}
afterEach(() => TestBed.resetTestingModule());
describe('Organization context selector', () => {
  it('loads only memberships for an operator and retains rows on a failed reload', () => {
    const s = setup();
    expect(s.component.organizations()?.registros).toEqual([org]);
    expect(s.all).not.toHaveBeenCalled();
    s.mine.mockReturnValue(throwError(() => new Error('synthetic failure')));
    s.component.retry();
    expect(s.component.organizations()?.registros).toEqual([org]);
    expect(s.component.loadFailed()).toBe(true);
  });
  it('prevents concurrent context changes and navigates only on success', () => {
    const s = setup();
    s.component.select(org);
    s.component.select(org);
    expect(s.change).toHaveBeenCalledTimes(1);
    expect(s.navigateByUrl).not.toHaveBeenCalled();
    s.response.next({});
    expect(s.navigateByUrl).toHaveBeenCalledWith('/dashboard');
  });
  it('does not navigate after the view is destroyed', () => {
    const s = setup();
    s.component.select(org);
    s.fixture.destroy();
    s.response.next({});
    expect(s.navigateByUrl).not.toHaveBeenCalled();
  });
});

it('renders the native organization table with a named context action', () => {
  const s = setup(true);
  const root = s.fixture.nativeElement as HTMLElement;
  expect(root.querySelectorAll('table tbody tr')).toHaveLength(1);
  expect(root.querySelectorAll('table thead th[scope="col"]')).toHaveLength(3);
  const enter = root.querySelector<HTMLButtonElement>('button[aria-label="Ingresar a Synthetic"]')!;
  expect(enter).toBeTruthy();
  enter.click();
  expect(s.change).toHaveBeenCalledTimes(1);
});
