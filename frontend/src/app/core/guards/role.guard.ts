import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SessionStore } from '../auth/session.store';
export const roleGuard: CanActivateFn = (route) => {
  const allowed = route.data['roles'] as readonly string[] | undefined;
  const session = inject(SessionStore);
  return (
    !allowed ||
    allowed.some((role) => session.roles().includes(role)) ||
    inject(Router).parseUrl('/403')
  );
};
