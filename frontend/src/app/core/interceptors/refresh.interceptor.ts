import { HttpErrorResponse, HttpEventType, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { EMPTY, catchError, filter, switchMap, throwError } from 'rxjs';
import { RefreshService } from '../auth/refresh.service';
import { SessionStore } from '../auth/session.store';
import { isSameOriginRequest } from './same-origin-request';
/** Never replay an operation in a different user/session/company context. */
export const refreshInterceptor: HttpInterceptorFn = (request, next) => {
  if (!isSameOriginRequest(request.url)) return next(request);
  const refresh = inject(RefreshService);
  const session = inject(SessionStore);
  const owner = session.tokens()?.userId;
  const ctx = session.contextId();
  const sid = session.sessionId;
  const organization = session.organizationId();
  const originalToken = session.accessToken;
  const same = () =>
    sid === session.sessionId &&
    owner === session.tokens()?.userId &&
    ctx === session.contextId() &&
    organization === session.organizationId();
  const isAuthEndpoint =
    (request.method === 'DELETE' &&
      !!sid &&
      request.url.toLowerCase().endsWith(`/api/auth/sessions/${sid.toLowerCase()}`)) ||
    /\/api\/auth\/(login|register|refresh|logout|logout-all|password\/change|session\/validate|mfa\/[^/]+|contexto\/[^/]+)$/.test(
      request.url,
    );
  return next(request).pipe(
    catchError((error: unknown) => {
      if (
        !(error instanceof HttpErrorResponse) ||
        error.status !== 401 ||
        isAuthEndpoint ||
        !session.hasStoredSession ||
        !same() ||
        session.contextChanging()
      ) {
        return throwError(() => error);
      }
      if (
        session.accessToken &&
        session.accessToken !== originalToken &&
        session.hasUsableAccessToken
      )
        return next(
          request.clone({ setHeaders: { Authorization: `Bearer ${session.accessToken}` } }),
        );
      return refresh
        .renew()
        .pipe(
          switchMap((tokens) =>
            same() && !session.contextChanging()
              ? next(
                  request.clone({ setHeaders: { Authorization: `Bearer ${tokens.accessToken}` } }),
                )
              : throwError(() => new Error('El contexto cambió.')),
          ),
        );
    }),
    filter((event) => event.type !== HttpEventType.Response || isAuthEndpoint || same()),
    catchError((error: unknown) => {
      // Errors bypass filter; obsolete requests must not reach global or local error handlers.
      if (!isAuthEndpoint && !same()) return EMPTY;
      return throwError(() => error);
    }),
  );
};
