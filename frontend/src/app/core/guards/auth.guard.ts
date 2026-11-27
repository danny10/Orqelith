import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SessionStore } from '../auth/session.store';
export const authGuard: CanActivateFn = () => {
  const session = inject(SessionStore),
    router = inject(Router);
  if (!session.loggedIn()) return router.parseUrl('/auth/login');
  return !session.passwordChangeRequired() || router.parseUrl('/auth/cambiar-contrasena-inicial');
};
export const initialPasswordGuard: CanActivateFn = () => {
  const session = inject(SessionStore),
    router = inject(Router);
  return !session.loggedIn()
    ? router.parseUrl('/auth/login')
    : session.passwordChangeRequired() || router.parseUrl('/cambiar-contrasena');
};
