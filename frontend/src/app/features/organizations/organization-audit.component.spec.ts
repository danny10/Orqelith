import { describe, expect, it } from 'vitest';
import { auditDate, auditLabel, auditValue } from './organization-audit.component';
describe('Presentación y fechas de auditoría', () => {
  it('retains local time and inclusive day bounds', () => {
    expect(auditDate('2026-11-24', '', false)).toBe(
      new Date(2026, 10, 24, 0, 0, 0, 0).toISOString(),
    );
    expect(auditDate('2026-11-24', '', true)).toBe(
      new Date(2026, 10, 24, 23, 59, 59, 999).toISOString(),
    );
  });
  it('rejects invalid dates and times', () => {
    expect(auditDate('2026-02-30', '', false)).toBeUndefined();
    expect(auditDate('2026-02-28', '25:00', true)).toBeUndefined();
  });
  it('formats automatic suspension without changing technical values', () => {
    expect(auditLabel('SuspendidoPorOrganizacion')).toBe('Suspendido por organización');
    expect(auditValue('SuspendidoPorOrganizacion', 'true')).toBe('Sí');
    expect(auditValue('SuspendidoPorOrganizacion', 'false')).toBe('No');
    expect(auditValue('Other', 'false')).toBe('false');
  });
  it('labels recovery code consumption without displaying the credential', () => {
    expect(auditLabel('MFA_RECOVERY_CODE_USED')).toBe('Código de recuperación MFA utilizado');
  });
  it('formats known audit values without changing unknown technical keys', () => {
    expect(auditLabel('ORGANIZACION_DESACTIVADA')).toBe('Organización desactivada');
    expect(auditLabel('NUEVO_EVENTO')).toBe('NUEVO_EVENTO');
    expect(auditValue('Activa', 'false')).toBe('Inactivo/a');
  });
});

import { safeAuditValue, auditActionLabel } from './audit-presentation';
import type { AuditEntry } from '../../core/api/organization-management.contracts';
it('oculta identificadores técnicos y objetos internos', () => {
  expect(safeAuditValue('a 12345678-1234-1234-1234-123456789abc')).toBe('a [referencia interna]');
  expect(safeAuditValue({ token: 'private' })).toBe('Detalle interno protegido');
});
it('distingue la pausa y reanudación sin cambiar el evento almacenado', () => {
  const row = {
    accion: 'modulo.admision.actualizada',
    valoresNuevos: '{"admiteAltas":false}',
  } as AuditEntry;
  expect(auditActionLabel(row)).toBe('Módulo pausado');
  expect(auditActionLabel({ ...row, valoresNuevos: '{"admiteAltas":true}' })).toBe(
    'Módulo reanudado',
  );
});
