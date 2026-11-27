import { Injectable, DestroyRef, inject } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { Router } from '@angular/router';
import {
  catchError,
  EMPTY,
  exhaustMap,
  filter,
  fromEvent,
  merge,
  timer,
  switchMap,
  of,
} from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AuthService } from './auth.service';
import { RefreshService } from './refresh.service';

/** Checks Auth directly to learn when another browser revoked this session.
 * The backend is authoritative; a 401 forces local logout. Offline errors do not.
 * Revocations are detected within about five seconds while the app is open.
 */
@Injectable({ providedIn: 'root' })
export class SessionRevocationMonitor {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly refresh = inject(RefreshService);
  private readonly destroyRef = inject(DestroyRef);

  constructor() {
    const visibility = fromEvent(document, 'visibilitychange').pipe(
      filter(() => document.visibilityState === 'visible'),
    );
    merge(timer(0, 5_000), fromEvent(window, 'focus'), visibility)
      .pipe(
        filter(() => this.auth.session.loggedIn() && !this.auth.session.contextChanging()),
        exhaustMap(() => {
          // Un JWT de 15 min puede vencer con la sesión de 8 h aún válida.
          // Renovar antes de validate evita confundir expiración con revocación.
          const storedRefresh = this.auth.session.hasStoredSession;
          const preflight$ =
            this.auth.session.isNearExpiry() && storedRefresh
              ? this.refresh.renew().pipe(switchMap(() => of(true)))
              : of(true);
          return preflight$.pipe(
            switchMap(() => {
              const checkedAccessToken = this.auth.session.accessToken;
              return this.auth.validateSession().pipe(
                catchError((error: unknown) => {
                  const unauthorized =
                    error instanceof HttpErrorResponse &&
                    (error.status === 401 || error.status === 403);
                  if (
                    unauthorized &&
                    checkedAccessToken &&
                    this.auth.session.accessToken === checkedAccessToken
                  ) {
                    this.auth.session.clear();
                    void this.router.navigateByUrl('/auth/login');
                  }
                  return EMPTY;
                }),
              );
            }),
            catchError(() => EMPTY),
          );
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe();
  }
}
