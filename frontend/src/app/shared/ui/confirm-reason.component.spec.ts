import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { describe, expect, it, vi } from 'vitest';
import { ConfirmReasonComponent, ConfirmReasonData } from './confirm-reason.component';

function create(minTrimmedLength?: number, initialReason?: string) {
  const data: ConfirmReasonData = {
    title: 'Confirmar',
    description: 'Prueba',
    confirmLabel: 'Confirmar',
    minTrimmedLength,
    initialReason,
  };
  const close = vi.fn();
  TestBed.configureTestingModule({
    providers: [
      { provide: MAT_DIALOG_DATA, useValue: data },
      { provide: MatDialogRef, useValue: { close } },
    ],
  });
  const component = TestBed.createComponent(ConfirmReasonComponent).componentInstance;
  return { component, close };
}
describe('Motivo corporativo', () => {
  it('mantiene el mínimo anterior cuando no se solicita otro', () => {
    const { component, close } = create();
    component.reason.setValue(' a ');
    component.confirm();
    expect(close).toHaveBeenCalledWith('a');
  });
  it('restores the reason without confirming the operation automatically', () => {
    const { component, close } = create(5, 'Motivo conservado');
    expect(component.reason.value).toBe('Motivo conservado');
    expect(close).not.toHaveBeenCalled();
    component.confirm();
    expect(close).toHaveBeenCalledWith('Motivo conservado');
  });
  it('no confirma motivos cortos, vacíos o demasiado largos', () => {
    const { component, close } = create(5);
    for (const text of ['   ', '  abc ', 'a'.repeat(501)]) {
      component.reason.setValue(text);
      component.confirm();
    }
    expect(close).not.toHaveBeenCalled();
    component.reason.setValue('  motivo válido  ');
    component.confirm();
    expect(close).toHaveBeenCalledWith('motivo válido');
  });
});
