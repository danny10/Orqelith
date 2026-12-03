import { describe, expect, it } from 'vitest';
import { isBackgroundRequest } from './background-request';

describe('Loading presentation for current read contracts', () => {
  it.each([
    '/api/estructura/unidades/listar',
    '/api/estructura/sucursales/propias/listar',
    '/api/estructura/sucursales/branch/asignaciones/listar',
    '/api/flujos/reglas/listar',
    '/api/flujos/solicitudes/listar',
    '/api/flujos/responsables/listar',
    '/api/personal/cuentas/listar',
    '/api/auth/sessions',
    '/api/organizaciones/mias',
    '/api/organizaciones/listar',
  ])('does not show the global bar for POST %s', (path) => {
    expect(isBackgroundRequest('POST', path + '?x=1')).toBe(true);
  });
  it.each([
    ['POST', '/api/estructura/unidades'],
    ['PATCH', '/api/estructura/unidades/id'],
    ['PATCH', '/api/estructura/sucursales/branch/asignaciones/user'],
    ['POST', '/api/flujos/reglas'],
    ['PUT', '/api/flujos/solicitudes/id/decision'],
    ['POST', '/api/personal/cuentas'],
    ['PATCH', '/api/modulos/code/admision'],
    ['POST', '/api/organizaciones/estado/lote'],
  ])('keeps the global bar for %s %s', (method, path) => {
    expect(isBackgroundRequest(method, path)).toBe(false);
  });
  it('preserves session and module read exclusions', () => {
    expect(isBackgroundRequest('GET', '/api/auth/session/validate')).toBe(true);
    expect(isBackgroundRequest('POST', '/api/auth/session/activity')).toBe(true);
    expect(isBackgroundRequest('POST', '/api/auth/refresh')).toBe(true);
    expect(isBackgroundRequest('GET', '/api/modulos/actual')).toBe(true);
  });
});
