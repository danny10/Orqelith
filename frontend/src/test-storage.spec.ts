import { describe, expect, it, vi } from 'vitest';

describe('Browser storage in the unit-test environment', () => {
  it('uses the original jsdom storage with independent local and session data', () => {
    type StorageWindow = Pick<Window, 'localStorage' | 'sessionStorage'>;
    const scope = globalThis as typeof globalThis & { jsdom?: { window: StorageWindow } };
    const browser = scope.jsdom?.window;
    expect(browser).toBeDefined();
    const local = window.localStorage;
    const session = window.sessionStorage;
    expect(local).toBeDefined();
    expect(session).toBeDefined();
    expect(local).toBe(browser?.localStorage);
    expect(session).toBe(browser?.sessionStorage);
    expect(local).not.toBe(session);
    const key = 'orqelith.test.storage-probe';
    try {
      local.setItem(key, 'local');
      session.setItem(key, 'session');
      expect(local.getItem(key)).toBe('local');
      expect(session.getItem(key)).toBe('session');
    } finally {
      local.removeItem(key);
      session.removeItem(key);
    }
  });

  it('restores the original jsdom storage after an explicit test stub', () => {
    const actual = window.localStorage;
    expect(actual).toBeDefined();
    const replacement = { getItem: () => null };
    try {
      vi.stubGlobal('localStorage', replacement);
      expect(window.localStorage).toBe(replacement);
    } finally {
      vi.unstubAllGlobals();
    }
    expect(window.localStorage).toBe(actual);
    expect(typeof window.localStorage.setItem).toBe('function');
  });
});
