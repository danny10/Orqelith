import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { SessionStore } from './session.store';

describe('SessionStore', () => {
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
  });
  afterEach(() => vi.unstubAllGlobals());
  it('mantiene el token en memoria y limpia el contexto', () => {
    const store = TestBed.runInInjectionContext(() => new SessionStore());
    expect(store.loggedIn()).toBe(false);
    store.set({
      userId: 'user-1',
      email: 'test@example.com',
      accessToken: 'test-token',
      accessTokenExpiresAtUtc: '2099-01-01T00:00:00Z',
      refreshToken: 'refresh-token',
      roles: ['Operador'],
    });
    store.organizationId.set('org-1');
    expect(store.loggedIn()).toBe(true);
    expect(store.tokens()?.refreshToken).toBeUndefined();
    expect(sessionStorage.getItem('orqelith.session.v2')).not.toContain('refresh-token');
    const restored = new SessionStore();
    expect(restored.browserHandle).toBe(store.browserHandle);
    expect(restored.accessToken).toBeNull();
    expect(restored.hasStoredSession).toBe(true);
    expect(sessionStorage.getItem('orqelith.session.v2')).not.toContain('test-token');
    expect(store.roles()).toContain('Operador');
    store.clear();
    expect(store.loggedIn()).toBe(false);
    expect(store.organizationId()).toBeNull();
    expect(store.hasStoredSession).toBe(false);
  });
  it('distinguishes personal admission from an organization selection without granting roles', () => {
    const store = new SessionStore();
    const token = {
      userId: 'u',
      email: 'test@example.test',
      roles: [],
      accessToken: 'test-token',
      accessTokenExpiresAtUtc: '2099-01-01T00:00:00Z',
      organizationId: null,
    };
    store.set({ ...token, cuentaPersonal: true });
    expect(store.personalAccount()).toBe(true);
    expect(store.roles()).toEqual([]);
    expect(store.organizationId()).toBeNull();
    store.clear();
    expect(store.personalAccount()).toBe(false);
    store.set(token);
    expect(store.personalAccount()).toBe(false);
  });
  it('persists only identifiers and rejects a different logical session on restoration', () => {
    const store = new SessionStore();
    const sid = 'bce901e5-1111-2222-3333-444444444444';
    const make = (id: string) => ({
      userId: 'u',
      email: 'test@example.test',
      roles: ['Operador'],
      accessToken: `header.${btoa(JSON.stringify({ sid: id }))}.signature`,
      accessTokenExpiresAtUtc: '2099-01-01T00:00:00Z',
    });
    store.set(make(sid));
    expect(sessionStorage.getItem('orqelith.session.v2')).toBe(sid);
    expect(sessionStorage.getItem('orqelith.browser.handle.v2')).toMatch(/^[0-9a-f]{32}$/);
    const restored = new SessionStore();
    expect(restored.accessToken).toBeNull();
    expect(restored.matchesSession(make(sid))).toBe(true);
    expect(restored.matchesSession(make('aaaaaaaa-1111-2222-3333-444444444444'))).toBe(false);
  });

  it('keeps a pending refresh id across page instances until successful delivery', () => {
    const a = new SessionStore();
    const pending = a.beginRefreshAttempt();
    expect(pending).toMatch(/^[0-9a-f]{32}$/);
    const b = new SessionStore();
    expect(b.beginRefreshAttempt()).toBe(pending);
    b.completeRefreshAttempt(pending);
    const c = new SessionStore();
    expect(c.beginRefreshAttempt()).not.toBe(pending);
  });

  it('restores a newly opened tab using only noncredential identifiers', () => {
    const a = new SessionStore(),
      sid = 'bce901e5-1111-2222-3333-444444444444';
    const token = {
      userId: 'u',
      email: 'test@example.test',
      roles: [],
      accessToken: `header.${btoa(JSON.stringify({ sid }))}.signature`,
      accessTokenExpiresAtUtc: '2099-01-01T00:00:00Z',
      cambioContrasenaPendiente: true,
    };
    a.set(token);
    a.publishBrowserPointer();
    expect(a.passwordChangeRequired()).toBe(true);
    const marker = localStorage.getItem('orqelith.browser.pointer.v1')!;
    expect(marker).not.toContain(token.accessToken);
    expect(marker).not.toContain(token.email);
    sessionStorage.clear();
    const b = new SessionStore();
    expect(b.browserHandle).toBe(a.browserHandle);
    expect(b.hasStoredSession).toBe(true);
    expect(b.accessToken).toBeNull();
    expect(b.matchesSession(token)).toBe(true);
    b.set(token);
    b.clear();
    expect(localStorage.getItem('orqelith.browser.pointer.v1')).toBeNull();
  });
});
