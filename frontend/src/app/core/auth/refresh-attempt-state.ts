const ATTEMPT_PREFIX = 'orqelith.refresh.attempt.v1.';
const HANDLE_ID = /^[0-9a-f]{32}$/;

/** Persist only an operation identifier for idempotent refresh retries. */
export class RefreshAttemptState {
  private volatileAttempt: string | null = null;

  // Called only while holding the browser lock. Store an operation identifier, never
  // an access/refresh credential or the independent HttpOnly proof. Shared across tabs.
  private key(handle: string, sid: string | null): string {
    return `${ATTEMPT_PREFIX}${handle}.${sid ?? 'legacy'}`;
  }

  begin(handle: string, sid: string | null): string {
    const key = this.key(handle, sid);
    const make = () =>
      Array.from(crypto.getRandomValues(new Uint8Array(16)), (n) =>
        n.toString(16).padStart(2, '0'),
      ).join('');
    for (const kind of ['localStorage', 'sessionStorage'] as const) {
      try {
        const storage = window[kind];
        const pending = storage.getItem(key);
        if (pending && HANDLE_ID.test(pending)) return pending;
        const nonce = make();
        storage.setItem(key, nonce);
        this.volatileAttempt = nonce;
        return nonce;
      } catch {
        /* storage unavailable; try the other storage */
      }
    }
    return (this.volatileAttempt ??= make());
  }

  complete(handle: string, sid: string | null, nonce: string): void {
    if (this.volatileAttempt === nonce) this.volatileAttempt = null;
    const key = this.key(handle, sid);
    for (const kind of ['localStorage', 'sessionStorage'] as const) {
      try {
        const storage = window[kind];
        if (storage.getItem(key) === nonce) storage.removeItem(key);
      } catch {
        /* storage unavailable */
      }
    }
  }
}
