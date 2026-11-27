import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { describe, expect, it, vi } from 'vitest';
import { ManagedMember } from '../../core/api/organization-management.contracts';
import {
  MemberDialogData,
  MemberOperationDialogComponent,
} from './member-operation-dialog.component';

const member = (id: string, active: boolean): ManagedMember => ({
  usuarioId: id,
  organizacionId: 'org',
  organizacion: 'Empresa',
  nombreCompleto: id,
  email: id + '@example.test',
  rol: 'Operador',
  permisos: 'clientes.read',
  activa: active,
  usuarioActivo: active,
  emailConfirmado: true,
});
function create(data: MemberDialogData) {
  const close = vi.fn();
  TestBed.configureTestingModule({
    providers: [
      { provide: MAT_DIALOG_DATA, useValue: data },
      { provide: MatDialogRef, useValue: { close } },
    ],
  });
  const fixture = TestBed.createComponent(MemberOperationDialogComponent);
  return { component: fixture.componentInstance, close };
}
describe('Resumen de operaciones de usuarios', () => {
  it('only submits accounts whose state needs to change', () => {
    const { component, close } = create({
      mode: 'accountEnable',
      rows: [member('inactive', false), member('active', true)],
      global: true,
    });
    expect(component.chosen().map((m) => m.usuarioId)).toEqual(['inactive']);
    expect(component.omitted()).toBe(1);
    component.reason.set('Prueba');
    component.confirm();
    expect(close).toHaveBeenCalledWith(
      expect.objectContaining({
        kind: 'batch',
        omitted: 1,
        rows: [expect.objectContaining({ usuarioId: 'inactive' })],
      }),
    );
  });
  it('does not submit an empty change and distinguishes an automatic suspension', () => {
    const { component, close } = create({
      mode: 'accountDisable',
      rows: [member('manual', false)],
      global: true,
    });
    component.reason.set('Prueba');
    component.confirm();
    expect(component.omitted()).toBe(1);
    expect(close).not.toHaveBeenCalled();
    expect(
      component.accountEligible({ ...member('automatic', false), suspendidoPorOrganizacion: true }),
    ).toBe(true);
  });
  it('keeps existing permissions when the same role is selected again', () => {
    const { component } = create({ mode: 'edit', rows: [member('operator', true)], global: true });
    component.changeRole('Operador');
    expect(component.permissions()).toEqual(['clientes.read']);
  });
});
