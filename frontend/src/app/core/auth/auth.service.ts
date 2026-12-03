import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Observable, map, tap, throwError, catchError, of, switchMap, retry, timer } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  ApiResponse,
  AuthTokens,
  LoginRequest,
  RegisterRequest,
  Paged,
  UserSession,
} from '../api/contracts';
import { SessionStore } from './session.store';
import { BrowserSessionLockService } from './browser-session-lock.service';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  readonly session = inject(SessionStore);
  private readonly browserLock = inject(BrowserSessionLockService);

  private forCurrentSession<T>(operation: () => Observable<T>): Observable<T> {
    const sid = this.session.sessionId;
    const user = this.session.tokens()?.userId;
    return this.browserLock.run(() => {
      if (!sid || sid !== this.session.sessionId || user !== this.session.tokens()?.userId)
        return throwError(() => new Error('La sesión cambió.'));
      return operation();
    });
  }

  private browserOptions() {
    return { headers: { 'X-Orqelith-Session': this.session.browserHandle }, withCredentials: true };
  }

  private unpack<T>(response: ApiResponse<T>): T {
    if (!response.success || response.data === null)
      throw new Error(response.message || 'Respuesta inválida');
    return response.data;
  }

  login(body: LoginRequest): Observable<AuthTokens> {
    return this.browserLock.run(() =>
      this.http
        .post<ApiResponse<AuthTokens>>(
          `${environment.authApi}/api/auth/login`,
          body,
          this.browserOptions(),
        )
        .pipe(
          map((r) => this.unpack(r)),
          tap((tokens) => {
            this.session.clear();
            this.session.set(tokens);
            this.session.publishBrowserPointer();
          }),
        ),
    );
  }

  register(body: RegisterRequest): Observable<void> {
    return this.http
      .post<ApiResponse<unknown>>(`${environment.authApi}/api/auth/register`, body)
      .pipe(
        map((r) => {
          if (!r.success) throw new Error(r.message);
        }),
      );
  }

  refresh(): Observable<AuthTokens> {
    const revision = this.session.revision;
    return this.browserLock.run(() => {
      // The cookie must be selected by the browser AFTER acquiring the lock.
      if (!this.session.hasStoredSession || this.session.revision !== revision)
        return throwError(() => new Error('La sesión cambió durante la renovación.'));
      const nonce = this.session.beginRefreshAttempt();
      const options = this.browserOptions();
      return this.http
        .post<ApiResponse<AuthTokens>>(
          `${environment.authApi}/api/auth/refresh`,
          {},
          {
            ...options,
            headers: { ...options.headers, 'X-Orqelith-Refresh-Attempt': nonce },
          },
        )
        .pipe(
          map((r) => this.unpack(r)),
          switchMap((tokens) => {
            if (this.session.revision !== revision)
              return throwError(() => new Error('La sesión cambió durante la renovación.'));
            if (
              !this.session.matchesSession(tokens) ||
              (this.session.loggedIn() &&
                (this.session.contextId() !== (tokens.contextId ?? null) ||
                  this.session.organizationId() !== (tokens.organizationId ?? null)))
            )
              return throwError(
                () =>
                  new HttpErrorResponse({
                    status: 401,
                    statusText: 'La sesión cambió en otra pestaña',
                  }),
              );
            this.session.completeRefreshAttempt(nonce);
            this.session.set(tokens);
            return of(tokens);
          }),
        );
    });
  }

  restore(): Observable<boolean> {
    // Restore from HttpOnly cookie before activating authenticated routes.
    if (this.session.hasUsableAccessToken) return of(true);
    const attemptedRevision = this.session.revision;
    if (!this.session.hasStoredSession) return of(false);
    return this.refresh().pipe(
      // Retry a transport failure using the same pending attempt. No retry for authorization
      // failures or rate limiting; the backend remains the authority on session validity.
      retry({
        count: 2,
        delay: (error: unknown, index: number) =>
          error instanceof HttpErrorResponse && [0, 408, 500, 502, 503, 504].includes(error.status)
            ? timer(index * 250)
            : throwError(() => error),
      }),
      map(() => true),
      catchError((error: unknown) => {
        // Do not clear a newer session saved while this request was in flight.
        if (this.session.revision !== attemptedRevision) {
          return of(this.session.hasUsableAccessToken);
        }
        // A transient failure is not a server-side revocation. Preserve the restoration
        // marker and attempt so another reload can recover. Guards still deny access.
        if (error instanceof HttpErrorResponse && [400, 401, 403].includes(error.status))
          this.session.clear();
        return of(false);
      }),
    );
  }

  changeContext(id: string): Observable<AuthTokens> {
    return this.contextRequest(`contexto/${encodeURIComponent(id)}`);
  }

  leaveContext(): Observable<AuthTokens> {
    return this.contextRequest('contexto/salir');
  }

  private contextRequest(path: string): Observable<AuthTokens> {
    const previous = this.session.revision;
    return this.browserLock.run(() => {
      if (this.session.revision !== previous)
        return throwError(() => new Error('La sesión cambió.'));
      return this.http
        .post<ApiResponse<AuthTokens>>(
          `${environment.authApi}/api/auth/${path}`,
          {},
          this.browserOptions(),
        )
        .pipe(
          map((r) => this.unpack(r)),
          switchMap((tokens) => {
            if (this.session.revision !== previous)
              return throwError(() => new Error('La sesión cambió.'));
            this.session.set(tokens);
            return of(tokens);
          }),
        );
    });
  }

  setupMfa(password: string): Observable<{ secret: string }> {
    return this.http.post<{ secret: string }>(`${environment.authApi}/api/auth/mfa/setup`, {
      password,
    });
  }

  generateMfaRecoveryCodes(password: string, codigo: string): Observable<{ codigos: string[] }> {
    const sid = this.session.sessionId;
    const user = this.session.tokens()?.userId;
    return this.forCurrentSession(() =>
      this.http
        .post<{ codigos: string[] }>(
          `${environment.authApi}/api/auth/mfa/recovery-codes`,
          { password, codigo },
          this.browserOptions(),
        )
        .pipe(
          map((response) => {
            if (sid !== this.session.sessionId || user !== this.session.tokens()?.userId)
              throw new Error('La sesión cambió.');
            return response;
          }),
        ),
    );
  }

  changeMfa(enabled: boolean, codigo: string, password?: string): Observable<void> {
    const body = enabled ? { codigo } : { codigo, password };
    return this.forCurrentSession(() =>
      this.http
        .post<void>(
          `${environment.authApi}/api/auth/mfa/${enabled ? 'enable' : 'disable'}`,
          body,
          this.browserOptions(),
        )
        .pipe(tap(() => this.session.clear())),
    );
  }

  changePassword(
    contrasenaActual: string,
    nuevaContrasena: string,
    confirmarContrasena: string,
  ): Observable<void> {
    return this.forCurrentSession(() =>
      this.http
        .post<void>(
          `${environment.authApi}/api/auth/password/change`,
          { contrasenaActual, nuevaContrasena, confirmarContrasena },
          this.browserOptions(),
        )
        .pipe(
          tap({
            next: () => this.session.clear(),
            error: (err: unknown) => {
              if (err instanceof HttpErrorResponse && err.status === 401) this.session.clear();
            },
          }),
        ),
    );
  }

  sendEmailConfirmation(): Observable<void> {
    return this.http.post<void>(`${environment.authApi}/api/auth/email/enviar-confirmacion`, {});
  }
  confirmEmail(userId: string, token: string): Observable<void> {
    return this.http.post<void>(`${environment.authApi}/api/auth/email/confirmar`, {
      usuarioId: userId,
      token,
    });
  }
  requestRecovery(email: string): Observable<void> {
    return this.http.post<void>(`${environment.authApi}/api/auth/email/recuperacion/solicitar`, {
      email,
    });
  }
  confirmRecovery(usuarioId: string, token: string, nuevaContrasena: string): Observable<void> {
    return this.http.post<void>(`${environment.authApi}/api/auth/email/recuperacion/confirmar`, {
      usuarioId,
      token,
      nuevaContrasena,
    });
  }

  /** Removes browser state even when the server is unreachable. */
  logout(): Observable<void> {
    return this.forCurrentSession(() =>
      this.http
        .post<void>(`${environment.authApi}/api/auth/logout`, {}, this.browserOptions())
        .pipe(tap({ next: () => this.session.clear(), error: () => this.session.clear() })),
    );
  }

  validateSession(): Observable<void> {
    return this.http.get<void>(`${environment.authApi}/api/auth/session/validate`);
  }

  /** Solo se invoca tras actividad real; las consultas de fondo no renuevan inactividad. */
  touchSession(): Observable<void> {
    return this.http.post<void>(`${environment.authApi}/api/auth/session/activity`, {});
  }

  sessions(
    pagina = 1,
    tamanoPagina = 10,
    ordenCampo = 'fechaCreacionUtc',
    ordenDireccion: 'asc' | 'desc' = 'desc',
  ): Observable<Paged<UserSession>> {
    return this.http
      .post<ApiResponse<Paged<UserSession>>>(`${environment.authApi}/api/auth/sessions`, {
        pagina,
        tamanoPagina,
        ordenCampo,
        ordenDireccion,
      })
      .pipe(map((r) => this.unpack(r)));
  }

  revokeSession(sessionId: string): Observable<void> {
    const request = () =>
      this.http.delete<void>(
        `${environment.authApi}/api/auth/sessions/${encodeURIComponent(sessionId)}`,
        this.browserOptions(),
      );
    // Only the current-session revocation writes/deletes this browser's cookie.
    return this.session.sessionId?.toLowerCase() === sessionId.toLowerCase()
      ? this.forCurrentSession(request)
      : request();
  }

  logoutAll(): Observable<void> {
    return this.forCurrentSession(() =>
      this.http
        .post<void>(`${environment.authApi}/api/auth/logout-all`, {}, this.browserOptions())
        .pipe(tap({ next: () => this.session.clear(), error: () => this.session.clear() })),
    );
  }
}
