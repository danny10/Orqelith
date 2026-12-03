import type { Unit, UnitType } from '../../core/api/structure.contracts';
import { planMerge } from '../../shared/ui/concurrency-merge';

export type Draft = {
  ownerKey: string;
  originalName: string;
  originalActive: boolean;
  org: string;
  ctx: string;
  tipo: UnitType;
  id: string | null;
  version: string | null;
  codigo: string;
  nombre: string;
  activa: boolean;
  motivo: string;
};

export function structureReviewPlan(d: Draft, unit: Unit) {
  return planMerge<string>([
    {
      key: 'name',
      label: 'Nombre',
      original: [d.originalName.trim()],
      draft: [d.nombre.trim()],
      current: [unit.nombre.trim()],
    },
    {
      key: 'active',
      label: 'Estado de la unidad',
      original: [d.originalActive ? 'Activa' : 'Inactiva'],
      draft: [d.activa ? 'Activa' : 'Inactiva'],
      current: [unit.activa ? 'Activa' : 'Inactiva'],
      requireChoice: d.activa !== d.originalActive,
    },
  ]);
}
