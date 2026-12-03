import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { AuditEntry } from '../../core/api/organization-management.contracts';
import { AuditDetailDialogComponent } from './audit-detail-dialog.component';
afterEach(() => TestBed.resetTestingModule());
describe('Audit detail', () => {
  it('shows permitted changes and excludes secrets and internal identifiers', () => {
    const entry: AuditEntry = {
      id: 'event',
      actorId: null,
      organizacionId: 'org',
      accion: 'MEMBRESIA_ACTUALIZADA',
      referencia: null,
      creadaUtc: '2026-01-01T00:00:00Z',
      entidad: 'Membresia',
      entidadId: null,
      valoresAnteriores: '{"Activa":true,"Token":"old-secret"}',
      valoresNuevos: '{"Activa":false,"Token":"new-secret"}',
      camposModificados: null,
      motivo: null,
      transactionId: null,
    };
    TestBed.configureTestingModule({
      providers: [
        { provide: MAT_DIALOG_DATA, useValue: entry },
        { provide: MatDialogRef, useValue: { close: vi.fn() } },
      ],
    });
    const f = TestBed.createComponent(AuditDetailDialogComponent);
    expect(f.componentInstance.changes).toEqual([
      { key: 'Activa', before: 'true', after: 'false' },
    ]);
    expect(f.componentInstance.value('Activa', 'false')).toBe('Inactivo/a');
  });
});
