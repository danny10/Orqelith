import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { SessionStore } from '../auth/session.store';
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const token = inject(SessionStore).accessToken;
  if (
    !token ||
    !request.url.startsWith('/') ||
    /\/api\/auth\/(login|register|refresh|email\/confirmar|email\/recuperacion\/solicitar|email\/recuperacion\/confirmar)$/.test(
      request.url,
    )
  )
    return next(request);
  return next(request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }));
};
