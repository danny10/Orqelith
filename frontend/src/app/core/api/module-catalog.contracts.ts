export interface ModuleAction {
  codigo: string;
  nombre: string;
  autorizada: boolean;
  disponible: boolean;
}

export function moduleActionLabel(action: ModuleAction): string {
  return !action.autorizada
    ? 'Sin permiso'
    : action.disponible === true
      ? 'Disponible'
      : 'Altas pausadas';
}

export interface ModuleEntry {
  codigo: string;
  dominio: string;
  nombre: string;
  descripcion: string;
  estado: 'backend_disponible' | 'planificado';
  puedeConsultar: boolean;
  puedeModificar: boolean;
  admiteConfiguracion: boolean;
  admiteAltas: boolean;
  version: string | null;
  dependencias: readonly string[];
  acciones: readonly ModuleAction[];
}

export interface ModuleContext {
  organizacionId: string;
  contextoId: string;
  puedeVerPlanificacion: boolean;
  puedeConfigurar: boolean;
  modulos: readonly ModuleEntry[];
}

// A response for a former context must never be rendered, even during a context switch.
export function matchesModuleContext(
  data: ModuleContext,
  organizationId: string,
  contextId: string,
): boolean {
  return (
    typeof data?.organizacionId === 'string' &&
    typeof data.contextoId === 'string' &&
    data.organizacionId.toLowerCase() === organizationId.toLowerCase() &&
    data.contextoId.toLowerCase() === contextId.toLowerCase()
  );
}

export function moduleAccessLabel(module: ModuleEntry): string {
  if (module.estado === 'planificado') return 'No disponible';
  if (module.puedeConsultar && module.puedeModificar) return 'Consulta y escritura autorizada';
  if (module.puedeConsultar) return 'Solo consulta';
  if (module.puedeModificar) return 'Escritura autorizada sin consulta';
  return 'Sin permiso operativo';
}

export interface ModuleAdmissionChange {
  organizacionId: string;
  contextoId: string;
  admiteAltas: boolean;
  version: string | null;
  motivo: string;
}

export function canConfigureAdmission(context: ModuleContext, module: ModuleEntry): boolean {
  return (
    context.puedeConfigurar === true &&
    module.estado === 'backend_disponible' &&
    module.admiteConfiguracion === true
  );
}

/** Check the latest server snapshot, not an old card or a confirmation dialog's captured permission. */
export function canSubmitAdmission(
  context: ModuleContext,
  code: string,
  change: ModuleAdmissionChange,
): boolean {
  const module = context.modulos.find((entry) => entry.codigo === code);
  const reason = change.motivo.trim();
  return (
    matchesModuleContext(context, change.organizacionId, change.contextoId) &&
    !!module &&
    canConfigureAdmission(context, module) &&
    module.version === change.version &&
    module.admiteAltas !== change.admiteAltas &&
    reason.length >= 5 &&
    reason.length <= 500
  );
}

/** Display dependency names from the current catalog; preserve known fallback labels. */
export function moduleDependencyLabels(
  module: ModuleEntry,
  catalog: readonly ModuleEntry[],
): string {
  return module.dependencias
    .map((code) => {
      const name = catalog.find((entry) => entry.codigo === code)?.nombre;
      return name || (code === 'clientes' ? 'Clientes' : code === 'cobros' ? 'Cobros' : code);
    })
    .join(', ');
}
