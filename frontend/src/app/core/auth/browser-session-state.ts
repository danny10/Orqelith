import { RefreshAttemptState } from './refresh-attempt-state';

const STORAGE_KEY = 'orqelith.session.v2';
const HANDLE_KEY = 'orqelith.browser.handle.v2';
const LEGACY_KEY = 'orqelith.session.dev.v1';
const SHARED_KEY = 'orqelith.browser.pointer.v1';
const SESSION_ID = /^[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i;
const HANDLE_ID = /^[0-9a-f]{32}$/;
interface BrowserPointer {
  handle: string;
  sid: string;
}

/** Browser storage holds only session selectors and operation identifiers, never credentials. */
export class BrowserSessionState {
  private adoptedSid: string | null = null;
  readonly handle = this.loadHandle();
  private readonly refreshAttempt = new RefreshAttemptState();
  private restorable = false;
  private expectedSessionId: string | null = null;

  constructor() {
    try {
      // Migrate an existing tab without retaining any JWT or user information.
      const marker = window.sessionStorage.getItem(STORAGE_KEY);
      // The previous delivery stored the 32-character browser handle, not a token.
      this.expectedSessionId =
        marker && SESSION_ID.test(marker) ? marker.toLowerCase() : this.adoptedSid;
      this.restorable = marker === this.handle || this.expectedSessionId !== null;
      window.sessionStorage.removeItem(LEGACY_KEY);
      if (!this.restorable) window.sessionStorage.removeItem(STORAGE_KEY);
      else if (this.adoptedSid) window.sessionStorage.setItem(STORAGE_KEY, this.adoptedSid);
    } catch {
      /* Storage unavailable */
    }
  }

  get hasStoredSession(): boolean {
    return this.restorable;
  }

  matchesSessionId(incoming: string | null): boolean {
    return !this.expectedSessionId || incoming === this.expectedSessionId;
  }

  remember(sid: string | null): void {
    this.restorable = true;
    this.expectedSessionId = sid;
    try {
      window.sessionStorage.setItem(STORAGE_KEY, this.expectedSessionId ?? this.handle);
    } catch {
      /* Storage unavailable */
    }
  }

  beginRefreshAttempt(): string {
    return this.refreshAttempt.begin(this.handle, this.expectedSessionId);
  }

  completeRefreshAttempt(nonce: string): void {
    this.refreshAttempt.complete(this.handle, this.expectedSessionId, nonce);
  }

  /** Publish only a cookie selector and logical-session id after an explicit successful login. */
  publishBrowserPointer(): void {
    const sid = this.expectedSessionId;
    if (!sid || !SESSION_ID.test(sid)) return;
    try {
      window.localStorage.setItem(SHARED_KEY, JSON.stringify({ handle: this.handle, sid }));
    } catch {
      /* unavailable */
    }
  }

  private readPointer(): BrowserPointer | null {
    try {
      const raw = window.localStorage.getItem(SHARED_KEY);
      if (!raw) return null;
      const pointer: unknown = JSON.parse(raw);
      if (
        typeof pointer === 'object' &&
        pointer !== null &&
        'handle' in pointer &&
        'sid' in pointer &&
        typeof pointer.handle === 'string' &&
        HANDLE_ID.test(pointer.handle) &&
        typeof pointer.sid === 'string' &&
        SESSION_ID.test(pointer.sid)
      )
        return { handle: pointer.handle, sid: pointer.sid.toLowerCase() };
    } catch {
      /* unavailable or invalid */
    }
    return null;
  }

  clear(): void {
    const pointer = this.readPointer();
    if (pointer?.handle === this.handle && pointer.sid === this.expectedSessionId) {
      try {
        window.localStorage.removeItem(SHARED_KEY);
      } catch {
        /* unavailable */
      }
    }
    this.restorable = false;
    this.expectedSessionId = null;
    try {
      window.sessionStorage.removeItem(STORAGE_KEY);
      window.sessionStorage.removeItem(LEGACY_KEY);
    } catch {
      /* Storage unavailable */
    }
  }

  private loadHandle(): string {
    try {
      const old = window.sessionStorage.getItem(HANDLE_KEY);
      if (old && HANDLE_ID.test(old)) return old;
      // A new tab may adopt the browser pointer. Existing tabs retain their own handle;
      // a mismatch on refresh is rejected rather than silently switching users.
      const pointer = this.readPointer();
      if (pointer) {
        window.sessionStorage.setItem(HANDLE_KEY, pointer.handle);
        this.adoptedSid = pointer.sid;
        return pointer.handle;
      }
    } catch {
      /* Storage unavailable */
    }
    const handle = Array.from(crypto.getRandomValues(new Uint8Array(16)), (n) =>
      n.toString(16).padStart(2, '0'),
    ).join('');
    try {
      window.sessionStorage.setItem(HANDLE_KEY, handle);
    } catch {
      /* Storage unavailable */
    }
    return handle;
  }
}
