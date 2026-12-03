import type { ProvisionDraft } from '../../core/api/organization-management.contracts';
import {
  newPersonal,
  validPersonal,
  validPasswordPair,
  documentNumber,
} from '../../core/api/personal-data';

export function newProvision(): ProvisionDraft {
  return {
    email: '',
    nombreCompleto: null,
    password: null,
    confirmarPassword: null,
    datosPersonales: newPersonal(),
    vincularExistente: false,
    enviarInvitacion: false,
  };
}
export function validProvision(value: ProvisionDraft): boolean {
  return (
    /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value.email.trim()) &&
    value.email.length <= 256 &&
    (value.vincularExistente ||
      (validPersonal(value.datosPersonales) &&
        validPasswordPair(value.password, value.confirmarPassword, value.enviarInvitacion)))
  );
}

export function validAdminProvision(admins: readonly ProvisionDraft[]): boolean {
  return (
    admins.length > 0 &&
    admins.every((a) => !a.vincularExistente && validProvision(a)) &&
    new Set(admins.map((a) => a.email.trim().toLowerCase())).size === admins.length &&
    new Set(
      admins.map((a) =>
        [
          a.datosPersonales.paisDocumento,
          a.datosPersonales.tipoDocumento,
          documentNumber(a.datosPersonales.numeroDocumento),
        ].join(':'),
      ),
    ).size === admins.length
  );
}
