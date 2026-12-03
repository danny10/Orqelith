import { Roles } from '../auth/roles';
import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SessionStore } from '../auth/session.store';
export const organizationGuard: CanActivateFn = () => {
  const session = inject(SessionStore);
  if (session.personalAccount()) return inject(Router).parseUrl('/mi-espacio');
  return (
    (!!session.organizationId() && !session.contextChanging()) ||
    inject(Router).parseUrl('/organizaciones')
  );
};
/** For global administration, explicit org IDs are permitted. Other roles may only open the selected company. */
export const organizationDetailGuard: CanActivateFn = (route) => {
  const session = inject(SessionStore);
  const router = inject(Router);
  if (session.contextChanging()) return router.parseUrl('/organizaciones');
  return (
    session.roles().includes(Roles.globalAdmin) ||
    (session.organizationId() !== null &&
      route.paramMap.get('id')?.toLowerCase() === session.organizationId()?.toLowerCase()) ||
    router.parseUrl('/403')
  );
};

export const companyNavigationGuard: CanActivateFn = () =>
  !inject(SessionStore).personalAccount() || inject(Router).parseUrl('/mi-espacio');
