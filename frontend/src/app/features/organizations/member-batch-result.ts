import { UserBatchResult } from '../../core/api/organization-management.contracts';
import type { BatchMode } from './member-operation-dialog.component';

export function batchResultMessage(
  result: UserBatchResult,
  mode: BatchMode,
  localOmitted: number,
): string {
  const unit = mode === 'accountEnable' || mode === 'accountDisable' ? 'Cuentas' : 'Membresías';
  const parts = [`${unit} procesadas: ${result.procesados}.`];
  if (localOmitted) parts.push(`Sin cambios según el listado: ${localOmitted}.`);
  if (result.omitidos) parts.push(`Sin cambios confirmados por el servidor: ${result.omitidos}.`);
  if (mode === 'accountEnable' && result.procesados)
    parts.push('El acceso requiere una organización y una membresía activas.');
  return parts.join(' ');
}
