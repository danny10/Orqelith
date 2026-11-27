import { describe, expect, it } from 'vitest';
import { batchResultMessage } from './member-batch-result';

describe('Resultado de operaciones masivas', () => {
  it('separates omitted by the list from omissions confirmed by the API', () => {
    expect(batchResultMessage({ procesados: 1, omitidos: 2 }, 'accountDisable', 1)).toBe(
      'Cuentas procesadas: 1. Sin cambios según el listado: 1. Sin cambios confirmados por el servidor: 2.',
    );
  });
  it('does not claim an account can sign in merely because it was administratively enabled', () => {
    expect(batchResultMessage({ procesados: 1, omitidos: 0 }, 'accountEnable', 0)).toContain(
      'El acceso requiere una organización y una membresía activas.',
    );
  });
  it('reports all server no-ops without claiming state changes', () => {
    expect(batchResultMessage({ procesados: 0, omitidos: 2 }, 'enable', 0)).toBe(
      'Membresías procesadas: 0. Sin cambios confirmados por el servidor: 2.',
    );
  });
});
