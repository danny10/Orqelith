import { Paged } from './contracts';
import { PersonalData, normalizePersonal, fullName } from './personal-data';
export interface OrganizationData {
  nombre: string;
  razonSocial: string | null;
  nombreComercial: string | null;
  tipoIdentificacion: string | null;
  numeroIdentificacion: string | null;
  correoCorporativo: string | null;
  telefono: string | null;
  sitioWeb: string | null;
  pais: string | null;
  departamento: string | null;
  ciudad: string | null;
  direccion: string | null;
  codigoPostal: string | null;
  representanteLegal: string | null;
  logotipoUrl: string | null;
  moneda: string | null;
  zonaHoraria: string | null;
  idioma: string | null;
}
export interface OrganizationDetail extends Partial<OrganizationData> {
  id: string;
  nombre: string;
  activa: boolean;
  rowVersion?: string;
  creadaUtc?: string;
  actualizadaUtc?: string;
  desactivadaUtc?: string;
  motivoDesactivacion?: string;
}
export interface DetailResponse {
  datos: OrganizationDetail;
  puedeEditar: boolean;
  organizacionesDisponibles?: number;
}
export interface AdminOrganization extends OrganizationDetail {
  usuarios: number;
  rowVersion: string;
}
export interface OrganizationPage extends Paged<AdminOrganization> {
  resumen: { total: number; activas: number; inactivas: number };
}
export interface OrganizationFilter {
  busqueda?: string;
  activa?: boolean;
  pais?: string;
  ciudad?: string;
  moneda?: string;
  tipoIdentificacion?: string;
  ordenCampo?: string;
  ordenDireccion?: 'asc' | 'desc';
}
export interface ProvisionUser {
  email: string;
  nombreCompleto: string | null;
  password: string | null;
  vincularExistente: boolean;
  enviarInvitacion: boolean;
  datosPersonales?: PersonalData | null;
  confirmarPassword?: string | null;
}
export interface ProvisionDraft extends ProvisionUser {
  datosPersonales: PersonalData;
  confirmarPassword: string | null;
}
/** Whitelist the properties accepted by the selected provisioning operation. */
export function normalizeProvision(value: ProvisionUser): ProvisionUser {
  return {
    email: value.email.trim(),
    vincularExistente: value.vincularExistente,
    nombreCompleto: value.vincularExistente ? null : value.nombreCompleto?.trim() || null,
    password: value.vincularExistente ? null : value.password || null,
    enviarInvitacion: !value.vincularExistente && value.enviarInvitacion,
    ...(!value.vincularExistente
      ? {
          datosPersonales: value.datosPersonales ? normalizePersonal(value.datosPersonales) : null,
          confirmarPassword: value.confirmarPassword || null,
          nombreCompleto: value.datosPersonales
            ? fullName(value.datosPersonales)
            : value.nombreCompleto?.trim() || null,
        }
      : {}),
  };
}
export interface ProvisionResult {
  usuarioId?: string;
  id?: string;
  administradorId?: string;
  invitacionEnviada: boolean | null;
}
export interface Member {
  usuarioId: string;
  nombreCompleto: string;
  email: string;
  rol: string;
  permisos: string;
  activa: boolean;
  usuarioActivo: boolean;
  emailConfirmado: boolean;
  membresiaVersion?: string;
}
export interface MemberFilter {
  busqueda?: string;
  rol?: string;
  activa?: boolean;
}
export interface MemberChange {
  rol: string;
  permisos: string[];
  activa: boolean;
  membresiaVersion?: string | null;
}
export interface AuditEntry {
  entidadNombre?: string | null;
  actorNombre?: string | null;
  organizacionNombre?: string | null;
  id: string;
  actorId: string | null;
  organizacionId: string | null;
  accion: string;
  referencia: string | null;
  creadaUtc: string;
  entidad: string | null;
  entidadId: string | null;
  valoresAnteriores: string | null;
  valoresNuevos: string | null;
  camposModificados: string | null;
  motivo: string | null;
  transactionId: string | null;
}
export interface AuditFilter {
  ordenCampo?: string;
  ordenDireccion?: 'asc' | 'desc';
  actorNombre?: string;
  accion?: string;
  entidad?: string;
  actorId?: string;
  desdeUtc?: string;
  hastaUtc?: string;
}
export interface Field {
  key: keyof OrganizationData;
  label: string;
  max: number;
  type?: string;
  restricted?: boolean;
}
export const ORGANIZATION_SECTIONS: readonly { title: string; fields: readonly Field[] }[] = [
  {
    title: 'Información empresarial',
    fields: [
      { key: 'nombre', label: 'Nombre de la organización', max: 180 },
      { key: 'razonSocial', label: 'Razón social', max: 250, restricted: true },
      { key: 'nombreComercial', label: 'Nombre comercial', max: 180 },
      { key: 'tipoIdentificacion', label: 'Tipo de identificación', max: 20, restricted: true },
      { key: 'numeroIdentificacion', label: 'NIT / identificación', max: 50, restricted: true },
      { key: 'representanteLegal', label: 'Representante legal', max: 180, restricted: true },
      { key: 'logotipoUrl', label: 'URL HTTPS del logotipo', max: 500, type: 'url' },
    ],
  },
  {
    title: 'Contacto y ubicación',
    fields: [
      { key: 'correoCorporativo', label: 'Correo corporativo', max: 256, type: 'email' },
      { key: 'telefono', label: 'Teléfono', max: 30, type: 'tel' },
      { key: 'sitioWeb', label: 'Sitio web HTTPS', max: 500, type: 'url' },
      { key: 'pais', label: 'País (código ISO, ej. CO)', max: 2 },
      { key: 'departamento', label: 'Departamento / región', max: 100 },
      { key: 'ciudad', label: 'Ciudad', max: 100 },
      { key: 'direccion', label: 'Dirección', max: 250 },
      { key: 'codigoPostal', label: 'Código postal', max: 20 },
    ],
  },
  {
    title: 'Configuración regional',
    fields: [
      { key: 'moneda', label: 'Moneda (ej. COP)', max: 3 },
      { key: 'zonaHoraria', label: 'Zona horaria (ej. America/Bogota)', max: 100 },
      { key: 'idioma', label: 'Idioma (ej. es-CO)', max: 10 },
    ],
  },
];
export function organizationData(source?: OrganizationDetail): OrganizationData {
  const result: OrganizationData = {
    nombre: '',
    razonSocial: null,
    nombreComercial: null,
    tipoIdentificacion: null,
    numeroIdentificacion: null,
    correoCorporativo: null,
    telefono: null,
    sitioWeb: null,
    pais: null,
    departamento: null,
    ciudad: null,
    direccion: null,
    codigoPostal: null,
    representanteLegal: null,
    logotipoUrl: null,
    moneda: null,
    zonaHoraria: null,
    idioma: null,
  };
  for (const section of ORGANIZATION_SECTIONS)
    for (const field of section.fields) {
      const val = source?.[field.key];
      if (field.key === 'nombre') result.nombre = val ?? '';
      else result[field.key] = val ?? null;
    }
  return result;
}
export const OPERATOR_PERMISSIONS = [
  'cobros.read',
  'cobros.write',
  'pagos.read',
  'pagos.write',
  'cobros.create',
  'cobros.update',
  'pagos.total',
  'pagos.abono',
  'flujos.solicitar',
  'flujos.resolver',
] as const;

export function normalizeOrganizationData(source: OrganizationData): OrganizationData {
  const result = organizationData();
  for (const section of ORGANIZATION_SECTIONS)
    for (const field of section.fields) {
      const value = source[field.key]?.trim();
      if (field.key === 'nombre') result.nombre = value ?? '';
      else result[field.key] = value || null;
    }
  return result;
}

export interface ManagedMember extends Member {
  organizacionId: string;
  organizacion: string;
  telefono?: string | null;
  version?: string | null;
  datosPersonales?: PersonalData | null;
  activacionAdministrativa?: boolean;
  cambioContrasenaPendiente?: boolean;
  organizacionActiva?: boolean;
  membresias?: ManagedMember[] | null;
  organizacionOrigenId?: string | null;
  suspendidoPorOrganizacion?: boolean;
}
export interface ManagedFilter extends MemberFilter {
  agruparUsuarios?: boolean;
  organizacionId?: string;
  usuarioActivo?: boolean;
  ordenCampo?: string;
  ordenDireccion?: 'asc' | 'desc';
}
export interface UserBatchResult {
  procesados: number;
  omitidos: number;
}
export interface MemberSelection {
  organizacionId: string;
  usuarioId: string;
  membresiaVersion: string | null;
}
export interface Destination {
  id: string;
  nombre: string;
}

export interface OrganizationSelection {
  id: string;
  rowVersion: string;
}
export interface OrganizationImpact {
  organizaciones: number;
  usuariosAfectados: number;
  cuentasDesactivadas: number;
  cuentasConAcceso: number;
  cuentasReactivadas: number;
}
export interface OrganizationBatchResult {
  impacto: OrganizationImpact;
  sesionesRevocadas: number;
  organizaciones: OrganizationDetail[];
}
