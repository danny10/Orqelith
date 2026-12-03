// UI hints only. Never use decoded JWT claims as an authorization decision.
export function readSessionId(token: string | null): string | null {
  const claims = readClaims(token);
  return typeof claims?.['sid'] === 'string' ? claims['sid'] : null;
}

export function hasSessionMfa(token: string | null): boolean {
  const claims = readClaims(token);
  const timestamp = claims?.['mfa_ts'];
  return (
    claims?.['amr'] === 'mfa' &&
    (typeof timestamp === 'string' || typeof timestamp === 'number') &&
    /^[0-9]+$/.test(String(timestamp)) &&
    Number.isSafeInteger(Number(timestamp)) &&
    Number(timestamp) > 0
  );
}

export function readClaims(token: string | null): Record<string, unknown> | null {
  if (!token) return null;
  try {
    const payload = token.split('.')[1];
    if (!payload) return null;
    const normalized = payload.replace(/-/g, '+').replace(/_/g, '/');
    const decoded: unknown = JSON.parse(
      atob(normalized.padEnd(Math.ceil(normalized.length / 4) * 4, '=')),
    );
    if (typeof decoded === 'object' && decoded !== null && !Array.isArray(decoded))
      return decoded as Record<string, unknown>;
  } catch {
    /* Unrecognized JWT format */
  }
  return null;
}
