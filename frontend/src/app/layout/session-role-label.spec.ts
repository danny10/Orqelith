import { describe, expect, it } from 'vitest';
import { computed, signal } from '@angular/core';
import { formatSessionRoles } from './session-role-label';

describe('formatSessionRoles', () => {
  it('muestra los roles recibidos del backend', () => {
    expect(formatSessionRoles(['AdministradorGlobal'])).toBe('Administrador Global');
    expect(formatSessionRoles(['AdministradorEmpresa'])).toBe('Administrador Empresa');
    expect(formatSessionRoles(['Operador'])).toBe('Operador');
    expect(formatSessionRoles(['Consulta'])).toBe('Consulta');
  });
  it('actualiza la etiqueta al cambiar los roles de la sesión', () => {
    const roles = signal(['Operador']);
    const label = computed(() => formatSessionRoles(roles()));
    expect(label()).toBe('Operador');
    roles.set(['AdministradorEmpresa']);
    expect(label()).toBe('Administrador Empresa');
  });
  it('conserva roles nuevos y múltiples sin inventar permisos', () => {
    expect(formatSessionRoles(['NuevoRol', 'Consulta', 'Consulta'])).toBe('Nuevo Rol · Consulta');
    expect(formatSessionRoles([])).toBe('Sin rol asignado');
  });
});
