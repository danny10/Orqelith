/** Role identifiers from the existing backend contract. Never use UI checks as API authorization. */
export const Roles = {
  globalAdmin: 'AdministradorGlobal',
  companyAdmin: 'AdministradorEmpresa',
  operator: 'Operador',
  consultation: 'Consulta',
} as const;
export type Role = (typeof Roles)[keyof typeof Roles];
