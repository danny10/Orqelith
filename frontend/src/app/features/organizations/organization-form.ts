import { FormControl, FormRecord, Validators } from '@angular/forms';
import {
  OrganizationData,
  ORGANIZATION_SECTIONS,
  organizationData,
  normalizeOrganizationData,
} from '../../core/api/organization-management.contracts';

/** Reuse existing controls to preserve the form's bindings and validator lifecycle. */
export function resetOrganizationForm(
  form: FormRecord<FormControl<string>>,
  required: (key: keyof OrganizationData) => boolean,
  source?: OrganizationData,
): void {
  const model = source ?? organizationData();
  for (const section of ORGANIZATION_SECTIONS)
    for (const field of section.fields) {
      const value = model[field.key] ?? '';
      const control = form.controls[field.key];
      if (control) {
        control.reset(value);
        continue;
      }
      const checks = [Validators.maxLength(field.max)];
      if (required(field.key)) checks.push(Validators.required, Validators.pattern(/\S/));
      if (field.type === 'email') checks.push(Validators.email);
      if (field.type === 'url') checks.push(Validators.pattern(/^https:\/\/[^\s]+$/i));
      if (field.key === 'pais') checks.push(Validators.pattern(/^[a-z]{2}$/i));
      if (field.key === 'moneda') checks.push(Validators.pattern(/^[a-z]{3}$/i));
      if (field.key === 'numeroIdentificacion')
        checks.push(Validators.pattern(/^[A-Za-z0-9. -]+$/), (control) =>
          control.value && !/[A-Za-z0-9]/.test(String(control.value))
            ? { identificacion: true }
            : null,
        );
      form.addControl(field.key, new FormControl(value, { nonNullable: true, validators: checks }));
    }
}

export function organizationFormData(form: FormRecord<FormControl<string>>): OrganizationData {
  const result = organizationData();
  for (const section of ORGANIZATION_SECTIONS)
    for (const field of section.fields) {
      const value = form.controls[field.key]?.value ?? '';
      if (field.key === 'nombre') result.nombre = value;
      else result[field.key] = value || null;
    }
  return normalizeOrganizationData(result);
}
