import { Injectable, InjectionToken, inject } from '@angular/core';
import { Observable, defer, firstValueFrom, from, throwError } from 'rxjs';
import { SessionStore } from './session.store';

export interface SessionLockManager {
  request<T>(name: string, callback: () => Promise<T>): Promise<T>;
}

export const BROWSER_SESSION_LOCKS = new InjectionToken<SessionLockManager | null>(
  'Browser session locks',
  {
    providedIn: 'root',
    factory: () =>
      typeof navigator !== 'undefined' && navigator.locks
        ? {
            request: (name, callback) =>
              navigator.locks.request(name, { mode: 'exclusive' }, callback),
          }
        : null,
  },
);

/** One lock per HttpOnly cookie, across all documents of this origin.
 * The lock remains held until the HTTP response (including Set-Cookie) arrives.
 * No credential is transmitted via storage or cross-document messages.
 */
@Injectable({ providedIn: 'root' })
export class BrowserSessionLockService {
  private readonly session = inject(SessionStore);
  private readonly locks = inject(BROWSER_SESSION_LOCKS);

  run<T>(operation: () => Observable<T>): Observable<T> {
    return defer(() => {
      if (!this.locks)
        return throwError(
          () =>
            new Error(
              'El navegador no admite la coordinación segura de sesiones. Utiliza un navegador actualizado y HTTPS.',
            ),
        );
      const name = `orqelith.auth.cookie.${this.session.browserHandle}`;
      // Once queued, finish the HTTP operation even if its original UI unsubscribes.
      // Releasing the lock early could let another tab send an obsolete cookie.
      return from(this.locks.request(name, () => firstValueFrom(operation())));
    });
  }
}
