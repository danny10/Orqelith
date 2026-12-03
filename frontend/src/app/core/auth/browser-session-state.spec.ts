import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { BrowserSessionState } from './browser-session-state';

const sid = 'bce901e5-1111-2222-3333-444444444444';
const otherSid = 'aaaaaaaa-1111-2222-3333-444444444444';

function memoryStorage() {
  const data = new Map<string, string>();
  return {
    getItem: (key: string) => data.get(key) ?? null,
    setItem: (key: string, value: string) => {
      data.set(key, value);
    },
    removeItem: (key: string) => {
      data.delete(key);
    },
  };
}

describe('BrowserSessionState', () => {
  beforeEach(() => {
    sessionStorage.clear();
    vi.stubGlobal('localStorage', memoryStorage());
  });
  afterEach(() => vi.unstubAllGlobals());

  it('persists only selectors and rejects a different session id after restoration', () => {
    const state = new BrowserSessionState();
    state.remember(sid);
    state.publishBrowserPointer();
    expect(localStorage.getItem('orqelith.browser.pointer.v1')).toBe(
      JSON.stringify({ handle: state.handle, sid }),
    );
    sessionStorage.clear();
    const nextTab = new BrowserSessionState();
    expect(nextTab.handle).toBe(state.handle);
    expect(nextTab.matchesSessionId(sid)).toBe(true);
    expect(nextTab.matchesSessionId(otherSid)).toBe(false);
    expect(nextTab.hasStoredSession).toBe(true);
  });

  it('does not erase another tab’s newer pointer when an old tab clears', () => {
    const first = new BrowserSessionState();
    first.remember(sid);
    first.publishBrowserPointer();
    const second = new BrowserSessionState();
    second.remember(otherSid);
    second.publishBrowserPointer();
    first.clear();
    expect(localStorage.getItem('orqelith.browser.pointer.v1')).toContain(otherSid);
    expect(first.hasStoredSession).toBe(false);
  });

  it('keeps the same pending attempt when persistent storage is unavailable', () => {
    const blocked = {
      getItem: () => {
        throw new Error('blocked');
      },
      setItem: () => {
        throw new Error('blocked');
      },
      removeItem: () => {
        throw new Error('blocked');
      },
    };
    vi.stubGlobal('localStorage', blocked);
    vi.stubGlobal('sessionStorage', blocked);
    const state = new BrowserSessionState();
    const attempt = state.beginRefreshAttempt();
    expect(state.beginRefreshAttempt()).toBe(attempt);
    state.completeRefreshAttempt(attempt);
    expect(state.beginRefreshAttempt()).not.toBe(attempt);
  });
});
