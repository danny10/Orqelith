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
  it('keeps a rejected edit for review without allowing another submission', () => {
    const original = member('operator', true);
    const { component, close } = create({
      mode: 'edit',
      rows: [original],
      global: true,
      review: {
        kind: 'edit',
        member: original,
        change: { rol: 'Consulta', permisos: [], activa: false },
      },
      conflictDetail: 'La membresía cambió.',
    });
    expect(component.role()).toBe('Consulta');
    expect(component.active()).toBe(false);
    expect(component.permissions()).toEqual([]);
    expect(component.valid()).toBe(false);
    component.confirm();
    expect(close).not.toHaveBeenCalled();
  });
  it('keeps a rejected batch selection and reason without resubmitting it', () => {
    const first = member('first', true);
    const second = member('second', true);
    const { component, close } = create({
      mode: 'disable',
      rows: [first, second],
      global: true,
      review: { kind: 'batch', rows: [second], target: '', reason: 'Motivo de prueba', omitted: 0 },
      conflictDetail: 'La membresía cambió.',
    });
    expect(component.chosen()).toEqual([second]);
    expect(component.reason()).toBe('Motivo de prueba');
    component.confirm();
    expect(close).not.toHaveBeenCalled();
  });
  it('restores a reviewed selection and submits only after explicit confirmation', () => {
    const first = { ...member('first', true), membresiaVersion: 'v2' };
    const second = { ...member('second', true), membresiaVersion: 'v2' };
    const { component, close } = create({
      mode: 'disable',
      rows: [first, second],
      global: true,
      initial: {
        kind: 'batch',
        rows: [second],
        target: '',
        reason: 'Motivo conservado',
        omitted: 0,
      },
    });
    expect(component.chosen()).toEqual([second]);
    expect(component.reason()).toBe('Motivo conservado');
    expect(close).not.toHaveBeenCalled();
    component.confirm();
    expect(close).toHaveBeenCalledWith(
      expect.objectContaining({ kind: 'batch', rows: [second], reason: 'Motivo conservado' }),
    );
  });
  it('keeps existing permissions when the same role is selected again', () => {
    const { component } = create({ mode: 'edit', rows: [member('operator', true)], global: true });
    component.changeRole('Operador');
    expect(component.permissions()).toEqual(['clientes.read']);
  });
});

describe('Reviewed batch with a completed membership', () => {
  it('keeps the reason, excludes completed and unrelated memberships and requires confirmation', () => {
    const done = { ...member('first', false), membresiaVersion: 'v2' };
    const pending = { ...member('second', true), membresiaVersion: 'v2' };
    const unrelated = { ...pending, organizacionId: 'other' };
    const row = { ...pending, membresias: [pending, unrelated] };
    const { component, close } = create({
      mode: 'disable',
      rows: [done, row],
      global: true,
      initial: {
        kind: 'batch',
        rows: [done, pending],
        target: '',
        reason: 'Motivo conservado',
        omitted: 0,
      },
    });
    expect(component.chosen()).toEqual([pending]);
    expect(component.omitted()).toBe(1);
    expect(component.reason()).toBe('Motivo conservado');
    component.toggle(unrelated);
    expect(component.chosen()).toEqual([pending]);
    expect(close).not.toHaveBeenCalled();
    component.confirm();
    expect(close).toHaveBeenCalledWith(
      expect.objectContaining({ kind: 'batch', rows: [pending], omitted: 1 }),
    );
  });
  it('does not submit when all selected memberships already have the requested state', () => {
    const done = { ...member('first', false), membresiaVersion: 'v2' };
    const { component, close } = create({
      mode: 'disable',
      rows: [done],
      global: true,
      initial: { kind: 'batch', rows: [done], target: '', reason: 'Motivo conservado', omitted: 0 },
    });
    expect(component.chosen()).toEqual([]);
    expect(component.valid()).toBe(false);
    component.confirm();
    expect(close).not.toHaveBeenCalled();
  });
});

describe('Selección explícita de membresías', () => {
  it('starts empty even when one user has one eligible membership', () => {
    const row = member('single', true);
    const { component, close } = create({ mode: 'disable', rows: [row], global: true });
    component.reason.set('Motivo válido');
    expect(component.chosen()).toEqual([]);
    expect(component.valid()).toBe(false);
    component.confirm();
    expect(close).not.toHaveBeenCalled();
    component.toggle(row);
    expect(component.chosen()).toEqual([row]);
    expect(component.valid()).toBe(true);
  });
  it('permits selecting and deselecting both memberships of one user independently', () => {
    const first = member('same', true);
    const second = { ...first, organizacionId: 'other' };
    const row = { ...first, membresias: [first, second] };
    const { component } = create({ mode: 'disable', rows: [row], global: true });
    expect(component.chosen()).toEqual([]);
    component.toggle(first);
    component.toggle(second);
    expect(component.chosen()).toEqual([first, second]);
    expect(component.withoutAccess()).toBe(1);
    component.toggle(first);
    expect(component.chosen()).toEqual([second]);
    expect(component.withAccess()).toBe(1);
  });
});
