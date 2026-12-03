import { Roles } from './roles';
import { SessionStore } from './session.store';

export function initialAccessPath(session: SessionStore): string | null {
  if (session.passwordChangeRequired()) return '/auth/cambiar-contrasena-inicial';
  if (session.globalMfaRequired()) return '/auth/configurar-mfa';
  return null;
}

export function postLoginPath(session: SessionStore): string {
  return (
    initialAccessPath(session) ??
    (session.personalAccount()
      ? '/mi-espacio'
      : session.organizationId() && !session.roles().includes(Roles.globalAdmin)
        ? '/dashboard'
        : '/organizaciones')
  );
}
