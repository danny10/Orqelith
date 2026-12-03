import { describe, expect, it } from 'vitest';
import { hasSessionMfa, readSessionId } from './session-claims';

const jwt = (claims: unknown) =>
  `header.${btoa(JSON.stringify(claims)).replace(/=/g, '').replace(/\+/g, '-').replace(/\//g, '_')}.signature`;

describe('session claims for UI only', () => {
  it('decodes the logical session without accepting non-string identifiers', () => {
    expect(readSessionId(jwt({ sid: 'session-id' }))).toBe('session-id');
    expect(readSessionId(jwt({ sid: 123 }))).toBeNull();
    expect(readSessionId(null)).toBeNull();
    expect(readSessionId('bad.token')).toBeNull();
    expect(readSessionId(jwt([]))).toBeNull();
  });
  it('requires the MFA marker and a positive safe integral timestamp', () => {
    expect(hasSessionMfa(jwt({ amr: 'mfa', mfa_ts: '123' }))).toBe(true);
    expect(hasSessionMfa(jwt({ amr: 'mfa', mfa_ts: 123 }))).toBe(true);
    for (const value of [0, -1, 1.2, '1e3', '9007199254740992', null]) {
      expect(hasSessionMfa(jwt({ amr: 'mfa', mfa_ts: value }))).toBe(false);
    }
    expect(hasSessionMfa(jwt({ amr: 'pwd', mfa_ts: 123 }))).toBe(false);
    expect(hasSessionMfa('invalid')).toBe(false);
  });
});
