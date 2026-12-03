import { FormControl, FormRecord } from '@angular/forms';
import { describe, expect, it } from 'vitest';
import { organizationData } from '../../core/api/organization-management.contracts';
import { resetOrganizationForm, organizationFormData } from './organization-form';

describe('Organization form mapping', () => {
  it('retains control instances, required validation and nullable optional fields', () => {
    const form = new FormRecord<FormControl<string>>({});
    resetOrganizationForm(form, (key) => key === 'nombre');
    const name = form.controls['nombre'];
    expect(name.invalid).toBe(true);
    resetOrganizationForm(form, (key) => key === 'nombre', {
      ...organizationData(),
      nombre: 'Empresa',
      telefono: '123',
    });
    expect(form.controls['nombre']).toBe(name);
    expect(name.value).toBe('Empresa');
    expect(name.valid).toBe(true);
    form.controls['telefono'].setValue('');
    expect(organizationFormData(form).telefono).toBeNull();
    expect(organizationFormData(form).nombre).toBe('Empresa');
  });
});
