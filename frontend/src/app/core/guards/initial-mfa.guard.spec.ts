import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  Router,
  RouterStateSnapshot,
  provideRouter,
} from '@angular/router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { SessionStore } from '../auth/session.store';
import { postLoginPath } from '../auth/access-navigation';
import {
  authGuard,
  initialMfaGuard,
  initialPasswordGuard,
  pendingGlobalMfaGuard,
} from './auth.guard';

describe('Mandatory Global Administrator MFA', () => {
  let session: SessionStore;
  let router: Router;
  const sid = 'bce901e5-1111-2222-3333-444444444444';

  function setSession(
    roles: string[],
    claims: Record<string, unknown> = {},
    passwordChange = false,
    personal = false,
  ) {
    session.set({
      userId: 'test-user',
      email: 'test@example.test',
      roles,
      accessToken: `header.${btoa(JSON.stringify({ sid, ...claims }))}.signature`,
      accessTokenExpiresAtUtc: '2099-01-01T00:00:00Z',
      cambioContrasenaPendiente: passwordChange,
      cuentaPersonal: personal,
      organizationId: null,
    });
  }

  function run(guard: typeof authGuard) {
    return TestBed.runInInjectionContext(() =>
      guard(new ActivatedRouteSnapshot(), {} as RouterStateSnapshot),
    );
  }

  beforeEach(() => {
    sessionStorage.clear();
    const storage = new Map<string, string>();
    vi.stubGlobal('localStorage', {
      getItem: (key: string) => storage.get(key) ?? null,
      setItem: (key: string, value: string) => {
        storage.set(key, value);
      },
      removeItem: (key: string) => {
        storage.delete(key);
      },
    });
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    session = TestBed.inject(SessionStore);
    router = TestBed.inject(Router);
  });

  afterEach(() => {
    sessionStorage.clear();
    vi.unstubAllGlobals();
  });

  it('redirects a new Global away from shell routes', () => {
    setSession(['AdministradorGlobal']);
    expect(postLoginPath(session)).toBe('/auth/configurar-mfa');
    expect(run(authGuard)).toEqual(router.parseUrl('/auth/configurar-mfa'));
    expect(run(initialMfaGuard)).toBe(true);
    expect(run(pendingGlobalMfaGuard)).toEqual(router.parseUrl('/auth/configurar-mfa'));
    expect(run(initialPasswordGuard)).toEqual(router.parseUrl('/auth/configurar-mfa'));
  });

  it('restores the restriction from the renewed JWT after page reload', () => {
    setSession(['AdministradorGlobal']);
    const original = session.tokens()!;
    const restored = new SessionStore();
    expect(restored.loggedIn()).toBe(false);
    expect(restored.hasStoredSession).toBe(true);
    expect(restored.matchesSession(original)).toBe(true);
    restored.set(original);
    expect(restored.globalMfaRequired()).toBe(true);
    expect(postLoginPath(restored)).toBe('/auth/configurar-mfa');
  });

  it.each([
    { amr: 'mfa' },
    { mfa_ts: '1795996800' },
    { amr: 'pwd', mfa_ts: '1795996800' },
    { amr: 'mfa', mfa_ts: 'invalid' },
  ])('rejects missing or invalid MFA claims for navigation: %j', (claims) => {
    setSession(['AdministradorGlobal'], claims);
    expect(run(authGuard)).toEqual(router.parseUrl('/auth/configurar-mfa'));
  });

  it('allows a Global with verified MFA and redirects away from setup', () => {
    setSession(['AdministradorGlobal'], {
      amr: 'mfa',
      mfa_ts: String(Math.floor(Date.now() / 1000)),
    });
    expect(session.globalMfaRequired()).toBe(false);
    expect(run(authGuard)).toBe(true);
    expect(postLoginPath(session)).toBe('/organizaciones');
    expect(run(initialMfaGuard)).toEqual(router.parseUrl('/organizaciones'));
  });

  it.each(['AdministradorEmpresa', 'Operador', 'Consulta'])(
    'preserves optional MFA and initial password change for %s',
    (role) => {
      setSession([role], {}, true);
      expect(postLoginPath(session)).toBe('/auth/cambiar-contrasena-inicial');
      expect(run(authGuard)).toEqual(router.parseUrl('/auth/cambiar-contrasena-inicial'));
      expect(run(initialPasswordGuard)).toBe(true);
      setSession([role]);
      expect(session.globalMfaRequired()).toBe(false);
      expect(run(authGuard)).toBe(true);
      expect(run(initialMfaGuard)).toEqual(router.parseUrl('/organizaciones'));
      session.organizationId.set('organization');
      expect(postLoginPath(session)).toBe('/dashboard');
    },
  );

  it('preserves personal space and prioritizes an existing initial password restriction', () => {
    setSession([], {}, false, true);
    expect(postLoginPath(session)).toBe('/mi-espacio');
    setSession(['AdministradorGlobal'], {}, true);
    expect(postLoginPath(session)).toBe('/auth/cambiar-contrasena-inicial');
    expect(run(initialMfaGuard)).toEqual(router.parseUrl('/auth/cambiar-contrasena-inicial'));
  });

  it('requires authentication again after logout clears the session', () => {
    setSession(['AdministradorGlobal']);
    session.clear();
    expect(run(authGuard)).toEqual(router.parseUrl('/auth/login'));
    expect(run(initialMfaGuard)).toEqual(router.parseUrl('/auth/login'));
    expect(run(pendingGlobalMfaGuard)).toBe(true);
  });
});
