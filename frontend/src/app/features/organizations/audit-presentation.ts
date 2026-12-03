import type { AuditEntry } from '../../core/api/organization-management.contracts';
export const labels: Record<string, string> = {
  'modulo.admision.actualizada': 'Admisión de módulo actualizada',
  'estructura.unidad.creada': 'Unidad creada',
  'estructura.unidad.actualizada': 'Unidad actualizada',
  'estructura.sucursal.asignacion.actualizada': 'Asignación de sucursal actualizada',
  'flujo.regla.guardada': 'Regla de aprobación guardada',
  'flujo.solicitud.creada': 'Solicitud creada',
  'flujo.solicitud.reemitida': 'Nueva solicitud vinculada',
  'flujo.solicitud.aprobar': 'Solicitud aprobada',
  'flujo.solicitud.aprobar.etapa': 'Etapa aprobada',
  'flujo.solicitud.rechazar': 'Solicitud rechazada',
  'flujo.solicitud.cancelar': 'Solicitud cancelada',
  'flujo.solicitud.reasignar': 'Solicitud reasignada',
  CUENTA_PERSONAL_CREADA: 'Cuenta personal creada',
  CUENTA_PERSONAL_DESACTIVADA: 'Cuenta personal desactivada',
  CUENTA_PERSONAL_REACTIVADA: 'Cuenta personal reactivada',
  OrganizacionModulo: 'Módulo de organización',
  UnidadOrganizacional: 'Unidad organizacional',
  AsignacionSucursal: 'Asignación de sucursal',
  ReglaFlujo: 'Regla de aprobación',
  SolicitudFlujo: 'Solicitud de aprobación',
  CuentaPersonal: 'Cuenta personal',
  admiteAltas: 'Admite nuevas altas',
  nombre: 'Nombre',
  codigo: 'Código',
  tipo: 'Tipo',
  activa: 'Estado',
  Nombre: 'Nombre',
  Codigo: 'Código',
  Titulo: 'Título',
  ReglaNombre: 'Regla',
  Estado: 'Estado',
  Motivo: 'Motivo',
  MotivoResolucion: 'Motivo de resolución',
  CambioContrasenaPendiente: 'Cambio inicial pendiente',
  NombreCompleto: 'Nombre completo',
  Email: 'Correo',
  PhoneNumber: 'Teléfono',
  CreadaUtc: 'Fecha de creación',
  ResueltaUtc: 'Fecha de resolución',
  ActivacionAdministrativa: 'Activación administrativa',
  EmailConfirmed: 'Correo confirmado',
  PerfilPersonalRegistrado: 'Perfil registrado',
  CamposPersonalesModificados: 'Campos personales modificados',
  Enviada: 'Enviada',
  asignada: 'Asignación activa',
  USUARIO_CREADO: 'Usuario creado',
  USUARIO_ACTUALIZADO: 'Usuario actualizado',
  USUARIO_VINCULADO: 'Usuario vinculado',
  USUARIO_DESACTIVADO: 'Cuenta desactivada',
  USUARIO_REACTIVADO: 'Cuenta reactivada',
  USUARIO_HABILITADO_PENDIENTE_ORGANIZACION: 'Cuenta habilitada pendiente de organización',
  USUARIO_SUSPENDIDO_POR_ORGANIZACION: 'Cuenta suspendida por organización',
  USUARIO_REACTIVADO_POR_ORGANIZACION: 'Cuenta reactivada por organización',
  USUARIO_SUSPENDIDO_POR_MEMBRESIA: 'Cuenta suspendida por membresía',
  USUARIO_REACTIVADO_POR_MEMBRESIA: 'Cuenta reactivada por membresía',
  INVITACION_REENVIADA: 'Invitación reenviada',
  MFA_RECOVERY_CODE_USED: 'Código de recuperación MFA utilizado',
  CONTRASENA_CAMBIADA: 'Contraseña cambiada',
  ORGANIZACION_DESACTIVADA: 'Organización desactivada',
  ORGANIZACION_REACTIVADA: 'Organización reactivada',
  ORGANIZACION_CREADA: 'Organización creada',
  ORGANIZACION_ACTUALIZADA: 'Organización actualizada',
  MEMBRESIA_ACTUALIZADA: 'Membresía actualizada',
  MEMBRESIA_ASIGNADA: 'Organización asignada al usuario',
  MEMBRESIA_CREADA: 'Membresía creada',
  CONTRASENA_INICIAL_CAMBIADA: 'Contraseña inicial cambiada',
  ACTIVACION_ADMINISTRATIVA: 'Activación administrativa',
  Usuario: 'Usuario',
  Organizacion: 'Organización',
  Membresia: 'Membresía',
  ActualizadaUtc: 'Fecha de actualización',
  DesactivadaUtc: 'Fecha de desactivación',
  DesactivadaPor: 'Responsable de desactivación',
  MotivoDesactivacion: 'Motivo de desactivación',
  Activa: 'Estado de membresía u organización',
  Activo: 'Estado de cuenta',
  SuspendidoPorOrganizacion: 'Suspendido por organización',
  Rol: 'Rol',
  Permisos: 'Permisos',
};
export function auditLabel(value: string): string {
  return labels[value] ?? value;
}
export function auditValue(key: string, value: string): string {
  if (['Activa', 'Activo', 'activa'].includes(key))
    return value === 'true' ? 'Activo/a' : value === 'false' ? 'Inactivo/a' : value;
  if (
    [
      'SuspendidoPorOrganizacion',
      'admiteAltas',
      'asignada',
      'CuentaPersonal',
      'CambioContrasenaPendiente',
      'ActivacionAdministrativa',
      'EmailConfirmed',
      'PerfilPersonalRegistrado',
      'Enviada',
    ].includes(key)
  )
    return value === 'true' ? 'Sí' : value === 'false' ? 'No' : value;
  if (key.endsWith('Utc') && value !== '—') {
    const d = new Date(value);
    if (Number.isFinite(d.getTime()))
      return new Intl.DateTimeFormat('es-CO', { dateStyle: 'medium', timeStyle: 'medium' }).format(
        d,
      );
  }
  return value;
}
interface Change {
  key: string;
  before: string;
  after: string;
}
export function auditChanges(entry: AuditEntry): Change[] {
  try {
    const before: Record<string, unknown> = entry.valoresAnteriores
      ? JSON.parse(entry.valoresAnteriores)
      : {};
    const after: Record<string, unknown> = entry.valoresNuevos
      ? JSON.parse(entry.valoresNuevos)
      : {};
    return Array.from(new Set([...Object.keys(before), ...Object.keys(after)]))
      .filter((k) => safeAuditField(k) && JSON.stringify(before[k]) !== JSON.stringify(after[k]))
      .map((key) => ({
        key,
        before:
          before[key] === undefined || before[key] === null ? '—' : safeAuditValue(before[key]),
        after: after[key] === undefined || after[key] === null ? '—' : safeAuditValue(after[key]),
      }));
  } catch {
    return [];
  }
}

const guid = /\b[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}\b/gi;
const allowedFields = new Set([
  ...Object.keys(labels).filter((k) => !k.includes('.') && k !== k.toUpperCase()),
  'RazonSocial',
  'NombreComercial',
  'TipoIdentificacion',
  'NumeroIdentificacion',
  'CorreoCorporativo',
  'Telefono',
  'SitioWeb',
  'Pais',
  'Departamento',
  'Ciudad',
  'Direccion',
  'CodigoPostal',
  'RepresentanteLegal',
  'Moneda',
  'ZonaHoraria',
  'Idioma',
  'LogotipoUrl',
  'MotivoDesactivacion',
  'AdmiteAltas',
  'Activa',
  'Activo',
  'Permisos',
  'Rol',
  'SuspendidoPorOrganizacion',
  'DesactivadaUtc',
  'ActualizadaUtc',
  'activa',
  'asignada',
]);
function safeAuditField(key: string) {
  return (
    allowedFields.has(key) &&
    !/id$|version|password|hash|token|secret|stamp|correlaci|transaction|desactivadapor/i.test(key)
  );
}
export function safeAuditValue(value: unknown): string {
  if (value === null || value === undefined) return '—';
  if (typeof value === 'string') return value.replace(guid, '[referencia interna]');
  if (typeof value === 'boolean' || typeof value === 'number') return String(value);
  if (Array.isArray(value) && value.every((v) => typeof v === 'string'))
    return value.map((v) => safeAuditValue(v)).join(', ');
  return 'Detalle interno protegido';
}
export function auditActionLabel(entry: AuditEntry): string {
  if (entry.accion === 'modulo.admision.actualizada') {
    try {
      const data = JSON.parse(entry.valoresNuevos ?? '{}');
      if (data.admiteAltas === true) return 'Módulo reanudado';
      if (data.admiteAltas === false) return 'Módulo pausado';
    } catch {
      /* legacy data */
    }
  }
  return auditLabel(entry.accion);
}
export const entityOptions = [
  'Organizacion',
  'Usuario',
  'Membresia',
  'OrganizacionModulo',
  'UnidadOrganizacional',
  'AsignacionSucursal',
  'ReglaFlujo',
  'SolicitudFlujo',
  'CuentaPersonal',
].map((value) => ({ value, label: auditLabel(value) }));
export const actionOptions = Object.entries(labels)
  .filter(([value]) => value.includes('.') || value === value.toUpperCase())
  .map(([value, label]) => ({ value, label }));
