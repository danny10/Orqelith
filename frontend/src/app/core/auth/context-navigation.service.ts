import { Injectable, inject } from '@angular/core';
import { Observable, defer, switchMap, finalize, of, throwError } from 'rxjs';
import { AuthTokens } from '../api/contracts';
import { AuthService } from './auth.service';
import { RefreshService } from './refresh.service';
@Injectable({ providedIn: 'root' })
export class ContextNavigationService {
  private readonly auth = inject(AuthService);
  private readonly refresh = inject(RefreshService);
  change(id: string | null): Observable<AuthTokens> {
    return defer(() => {
      if (this.auth.session.contextChanging())
        return throwError(() => new Error('Cambio de contexto en curso.'));
      this.auth.session.contextChanging.set(true);
      return this.refresh.whenIdle().pipe(
        switchMap(() => (this.auth.session.isNearExpiry() ? this.refresh.renew() : of(null))),
        switchMap(() => (id ? this.auth.changeContext(id) : this.auth.leaveContext())),
        finalize(() => this.auth.session.contextChanging.set(false)),
      );
    });
  }
}
