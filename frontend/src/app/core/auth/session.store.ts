import { Injectable, computed, signal } from '@angular/core';
import { AuthTokens } from '../api/contracts';

const STORAGE_KEY = 'orqelith.session.v2';
const HANDLE_KEY = 'orqelith.browser.handle.v2';
const LEGACY_KEY = 'orqelith.session.dev.v1';
const SHARED_KEY = 'orqelith.browser.pointer.v1';
const ATTEMPT_PREFIX = 'orqelith.refresh.attempt.v1.';
const SESSION_ID = /^[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i;
const HANDLE_ID = /^[0-9a-f]{32}$/;
interface BrowserPointer {
  handle: string;
  sid: string;
}
const EXPIRY_MARGIN_MS = 30_000;

@Injectable({ providedIn: 'root' })
export class SessionStore {
  private readonly current = signal<AuthTokens | null>(null);
  private adoptedSid: string | null = null;
  private readonly handle = this.loadHandle();
  private version = 0;
  private volatileAttempt: string | null = null;
  readonly tokens = this.current.asReadonly();
  readonly loggedIn = computed(() => this.current() !== null);
  readonly passwordChangeRequired = computed(
    () => this.current()?.cambioContrasenaPendiente === true,
  );
  readonly personalAccount = computed(() => this.current()?.cuentaPersonal === true);
  readonly email = computed(() => this.current()?.email ?? '');
  readonly roles = computed(() => this.current()?.roles ?? []);
  // Navigation only; the API validates the signed token and MFA freshness.
  readonly globalMfaRequired = computed(
    () => this.roles().includes('AdministradorGlobal') && !this.hasSessionMfa(this.accessToken),
  );
  readonly contextId = computed(() => this.current()?.contextId ?? null);
  readonly contextChanging = signal(false);
  readonly organizationId = signal<string | null>(null);
  readonly organizationName = signal<string | null>(null);
  readonly organizationRole = signal<string | null>(null);

  private restorable = false;
  private expectedSessionId: string | null = null;

  constructor() {
    try {
      // Migrate an existing tab without retaining any JWT or user information.
      const marker = sessionStorage.getItem(STORAGE_KEY);
      // The previous delivery stored the 32-character browser handle, not a token.
      this.expectedSessionId =
        marker && SESSION_ID.test(marker) ? marker.toLowerCase() : this.adoptedSid;
      this.restorable = marker === this.handle || this.expectedSessionId !== null;
      sessionStorage.removeItem(LEGACY_KEY);
      if (!this.restorable) sessionStorage.removeItem(STORAGE_KEY);
      else if (this.adoptedSid) sessionStorage.setItem(STORAGE_KEY, this.adoptedSid);
    } catch {
      /* Storage unavailable */
    }
  }

  get browserHandle(): string {
    return this.handle;
  }
  get revision(): number {
    return this.version;
  }
  get hasStoredSession(): boolean {
    return this.current() !== null || this.restorable;
  }

  set(tokens: AuthTokens): void {
    // Defence in depth: never store a refresh credential, even if an older API returns one.
    const safe: AuthTokens = { ...tokens, refreshToken: undefined };
    if (safe.organizationId !== undefined) {
      this.organizationId.set(safe.organizationId);
      this.organizationName.set(safe.organizationName ?? null);
      this.organizationRole.set(safe.organizationId ? (safe.roles[0] ?? null) : null);
    }
    this.version++;
    this.current.set(safe);
    this.restorable = true;
    this.expectedSessionId = this.sessionId?.toLowerCase() ?? null;
    try {
      sessionStorage.setItem(STORAGE_KEY, this.expectedSessionId ?? this.handle);
    } catch {
      /* Storage unavailable */
    }
  }

  // Called only while holding the browser lock. Store an operation identifier, never
  // an access/refresh credential or the independent HttpOnly proof. Shared across tabs.
  private get refreshAttemptKey(): string {
    return `${ATTEMPT_PREFIX}${this.handle}.${this.expectedSessionId ?? 'legacy'}`;
  }

  beginRefreshAttempt(): string {
    const key = this.refreshAttemptKey;
    const make = () =>
      Array.from(crypto.getRandomValues(new Uint8Array(16)), (n) =>
        n.toString(16).padStart(2, '0'),
      ).join('');
    for (const kind of ['localStorage', 'sessionStorage'] as const) {
      try {
        const storage = globalThis[kind];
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

  completeRefreshAttempt(nonce: string): void {
    if (this.volatileAttempt === nonce) this.volatileAttempt = null;
    const key = this.refreshAttemptKey;
    for (const kind of ['localStorage', 'sessionStorage'] as const) {
      try {
        const storage = globalThis[kind];
        if (storage.getItem(key) === nonce) storage.removeItem(key);
      } catch {
        /* storage unavailable */
      }
    }
  }

  /** Publish only a cookie selector and logical-session id after an explicit successful login. */
  publishBrowserPointer(): void {
    const sid = this.expectedSessionId;
    if (!sid || !SESSION_ID.test(sid)) return;
    try {
      localStorage.setItem(SHARED_KEY, JSON.stringify({ handle: this.handle, sid }));
    } catch {
      /* unavailable */
    }
  }

  private readPointer(): BrowserPointer | null {
    try {
      const raw = localStorage.getItem(SHARED_KEY);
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

  setOrganization(id: string, name: string, role: string): void {
    this.organizationId.set(id);
    this.organizationName.set(name);
    this.organizationRole.set(role);
  }

  clear(): void {
    this.version++;
    const pointer = this.readPointer();
    if (pointer?.handle === this.handle && pointer.sid === this.expectedSessionId) {
      try {
        localStorage.removeItem(SHARED_KEY);
      } catch {
        /* unavailable */
      }
    }
    this.current.set(null);
    this.restorable = false;
    this.expectedSessionId = null;
    this.contextChanging.set(false);
    this.organizationId.set(null);
    this.organizationName.set(null);
    this.organizationRole.set(null);
    try {
      sessionStorage.removeItem(STORAGE_KEY);
      sessionStorage.removeItem(LEGACY_KEY);
    } catch {
      /* Storage unavailable */
    }
  }

  /** Used for display only; server-side authorization never trusts decoded claims. */
  get sessionId(): string | null {
    return this.readSessionId(this.accessToken);
  }

  matchesSession(tokens: AuthTokens): boolean {
    const current = this.current();
    const incoming = this.readSessionId(tokens.accessToken)?.toLowerCase() ?? null;
    return (
      (!this.expectedSessionId || incoming === this.expectedSessionId) &&
      (!current || current.userId === tokens.userId)
    );
  }

  private readSessionId(token: string | null): string | null {
    const claims = this.readClaims(token);
    return typeof claims?.['sid'] === 'string' ? claims['sid'] : null;
  }

  private hasSessionMfa(token: string | null): boolean {
    const claims = this.readClaims(token);
    const timestamp = claims?.['mfa_ts'];
    return (
      claims?.['amr'] === 'mfa' &&
      (typeof timestamp === 'string' || typeof timestamp === 'number') &&
      /^[0-9]+$/.test(String(timestamp)) &&
      Number.isSafeInteger(Number(timestamp)) &&
      Number(timestamp) > 0
    );
  }

  private readClaims(token: string | null): Record<string, unknown> | null {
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

  get accessToken(): string | null {
    return this.current()?.accessToken ?? null;
  }
  get hasUsableAccessToken(): boolean {
    const tokens = this.current();
    return tokens !== null && this.isTokenUsable(tokens);
  }
  isNearExpiry(): boolean {
    return !this.hasUsableAccessToken;
  }
  private isTokenUsable(tokens: AuthTokens): boolean {
    const expiry = Date.parse(tokens.accessTokenExpiresAtUtc);
    return Number.isFinite(expiry) && expiry > Date.now() + EXPIRY_MARGIN_MS;
  }
  private loadHandle(): string {
    try {
      const old = sessionStorage.getItem(HANDLE_KEY);
      if (old && HANDLE_ID.test(old)) return old;
      // A new tab may adopt the browser pointer. Existing tabs retain their own handle;
      // a mismatch on refresh is rejected rather than silently switching users.
      const pointer = this.readPointer();
      if (pointer) {
        sessionStorage.setItem(HANDLE_KEY, pointer.handle);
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
      sessionStorage.setItem(HANDLE_KEY, handle);
    } catch {
      /* Storage unavailable */
    }
    return handle;
  }
}
