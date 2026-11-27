import { describe, expect, it } from 'vitest';
import {
  organizationData,
  normalizeOrganizationData,
  normalizeProvision,
} from './organization-management.contracts';

describe('Datos de organización', () => {
  it('conserva datos y no envía estado, id o rowVersion como campos editables', () => {
    const result = organizationData({ id: 'org', nombre: 'Demo', activa: true, rowVersion: 'old' });
    expect(result.nombre).toBe('Demo');
    expect(result).not.toHaveProperty('activa');
    expect(result).not.toHaveProperty('rowVersion');
  });
  it('normaliza campos opcionales vacíos sin mutar el borrador', () => {
    const draft = organizationData();
    draft.nombre = ' Demo ';
    draft.correoCorporativo = ' ';
    expect(normalizeOrganizationData(draft)).toMatchObject({
      nombre: 'Demo',
      correoCorporativo: null,
    });
    expect(draft.nombre).toBe(' Demo ');
  });
});

describe('Provisioning payload', () => {
  it('cannot transmit a linked account password, name, invitation or unexpected properties', () => {
    const input = {
      email: ' user@example.test ',
      nombreCompleto: 'Injected',
      password: 'injected-password',
      vincularExistente: true,
      enviarInvitacion: true,
      rol: 'AdministradorGlobal',
    };
    expect(normalizeProvision(input)).toEqual({
      email: 'user@example.test',
      nombreCompleto: null,
      password: null,
      vincularExistente: true,
      enviarInvitacion: false,
    });
  });
});
