import { DestroyRef, Injectable, inject } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { Router } from '@angular/router';
import { EMPTY, catchError, exhaustMap, filter, fromEvent, merge, throttleTime } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AuthService } from './auth.service';

/** Solo interacciones del usuario, nunca timers, validate, refresh ni listados automaticos. */
@Injectable({ providedIn: 'root' })
export class SessionActivityMonitor {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  constructor() {
    merge(
      fromEvent<PointerEvent>(document, 'pointerdown'),
      fromEvent<KeyboardEvent>(document, 'keydown'),
      fromEvent<WheelEvent>(document, 'wheel'),
      fromEvent<TouchEvent>(document, 'touchstart'),
    )
      .pipe(
        filter(
          (event) =>
            event.isTrusted &&
            !this.auth.session.contextChanging() &&
            this.auth.session.loggedIn() &&
            document.visibilityState === 'visible',
        ),
        throttleTime(20_000, undefined, { leading: true, trailing: false }),
        exhaustMap(() => {
          const checkedToken = this.auth.session.accessToken;
          return this.auth.touchSession().pipe(
            catchError((error: unknown) => {
              // La sesion revocada/vencida se limpia; los fallos de red transitorios no.
              const unauthorized =
                error instanceof HttpErrorResponse &&
                (error.status === 401 || error.status === 403);
              if (unauthorized && checkedToken && this.auth.session.accessToken === checkedToken) {
                this.auth.session.clear();
                void this.router.navigateByUrl('/auth/login');
              }
              return EMPTY;
            }),
          );
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe();
  }
}
