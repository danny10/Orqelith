import { Injectable, inject } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { Router } from '@angular/router';
import { Observable, catchError, defer, finalize, shareReplay, of, throwError } from 'rxjs';
import { AuthTokens } from '../api/contracts';
import { AuthService } from './auth.service';

@Injectable({ providedIn: 'root' })
export class RefreshService {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private pending$: Observable<AuthTokens> | null = null;

  whenIdle(): Observable<AuthTokens | null> {
    return this.pending$ ?? of(null);
  }

  renew(): Observable<AuthTokens> {
    return defer(() => {
      if (this.pending$) return this.pending$;
      const revision = this.auth.session.revision;
      const request = this.auth.refresh().pipe(
        catchError((error: unknown) => {
          if (
            error instanceof HttpErrorResponse &&
            [400, 401, 403].includes(error.status) &&
            this.auth.session.revision === revision
          ) {
            this.auth.session.clear();
            void this.router.navigateByUrl('/auth/login');
          }
          return throwError(() => error);
        }),
        finalize(() => {
          this.pending$ = null;
        }),
        shareReplay({ bufferSize: 1, refCount: false }),
      );
      this.pending$ = request;
      return request;
    });
  }
}
