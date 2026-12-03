import { hasSessionMfa, readSessionId } from './session-claims';
import { Roles } from './roles';
import { Injectable, computed, signal } from '@angular/core';
import { AuthTokens } from '../api/contracts';
import { BrowserSessionState } from './browser-session-state';

const EXPIRY_MARGIN_MS = 30_000;

@Injectable({ providedIn: 'root' })
export class SessionStore {
  private readonly current = signal<AuthTokens | null>(null);
  private readonly browser = new BrowserSessionState();
  private version = 0;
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
    () => this.roles().includes(Roles.globalAdmin) && !hasSessionMfa(this.accessToken),
  );
  readonly contextId = computed(() => this.current()?.contextId ?? null);
  readonly contextChanging = signal(false);
  readonly organizationId = signal<string | null>(null);
  readonly organizationName = signal<string | null>(null);
  readonly organizationRole = signal<string | null>(null);

  get browserHandle(): string {
    return this.browser.handle;
  }
  get revision(): number {
    return this.version;
  }
  get hasStoredSession(): boolean {
    return this.current() !== null || this.browser.hasStoredSession;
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
    this.browser.remember(this.sessionId?.toLowerCase() ?? null);
  }

  beginRefreshAttempt(): string {
    return this.browser.beginRefreshAttempt();
  }

  completeRefreshAttempt(nonce: string): void {
    this.browser.completeRefreshAttempt(nonce);
  }

  publishBrowserPointer(): void {
    this.browser.publishBrowserPointer();
  }

  setOrganization(id: string, name: string, role: string): void {
    this.organizationId.set(id);
    this.organizationName.set(name);
    this.organizationRole.set(role);
  }

  clear(): void {
    this.version++;
    this.browser.clear();
    this.current.set(null);
    this.contextChanging.set(false);
    this.organizationId.set(null);
    this.organizationName.set(null);
    this.organizationRole.set(null);
  }

  /** Used for display only; server-side authorization never trusts decoded claims. */
  get sessionId(): string | null {
    return readSessionId(this.accessToken);
  }

  matchesSession(tokens: AuthTokens): boolean {
    const current = this.current();
    const incoming = readSessionId(tokens.accessToken)?.toLowerCase() ?? null;
    return (
      this.browser.matchesSessionId(incoming) && (!current || current.userId === tokens.userId)
    );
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
}
