import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SessionStore } from '../auth/session.store';
import { initialAccessPath, postLoginPath } from '../auth/access-navigation';

export const authGuard: CanActivateFn = () => {
  const session = inject(SessionStore),
    router = inject(Router);
  if (!session.loggedIn()) return router.parseUrl('/auth/login');
  const required = initialAccessPath(session);
  return required ? router.parseUrl(required) : true;
};

export const initialPasswordGuard: CanActivateFn = () => {
  const session = inject(SessionStore),
    router = inject(Router);
  if (!session.loggedIn()) return router.parseUrl('/auth/login');
  if (session.passwordChangeRequired()) return true;
  return router.parseUrl(initialAccessPath(session) ?? '/cambiar-contrasena');
};

export const initialMfaGuard: CanActivateFn = () => {
  const session = inject(SessionStore),
    router = inject(Router);
  if (!session.loggedIn()) return router.parseUrl('/auth/login');
  if (session.passwordChangeRequired()) return router.parseUrl('/auth/cambiar-contrasena-inicial');
  return session.globalMfaRequired() || router.parseUrl(postLoginPath(session));
};

// Public routes remain public except for a signed-in Global with unfinished MFA setup.
export const pendingGlobalMfaGuard: CanActivateFn = () => {
  const session = inject(SessionStore);
  return (
    !session.globalMfaRequired() ||
    inject(Router).parseUrl(initialAccessPath(session) ?? '/auth/configurar-mfa')
  );
};
