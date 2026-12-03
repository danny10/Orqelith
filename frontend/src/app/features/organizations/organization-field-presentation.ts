import type { OrganizationData } from '../../core/api/organization-management.contracts';
import { COUNTRIES, COMPANY_DOCUMENTS } from '../../shared/ui/form-catalogs';

export function displayOrganizationField(
  key: keyof OrganizationData,
  value: string | null | undefined,
): string {
  if (!value) return 'No registrado';
  if (key === 'idioma') {
    try {
      return new Intl.DisplayNames(['es'], { type: 'language' }).of(value) ?? value;
    } catch {
      return value;
    }
  }
  if (key === 'moneda') {
    try {
      const name = new Intl.DisplayNames(['es'], { type: 'currency' }).of(value);
      return name ? `${name} (${value})` : value;
    } catch {
      return value;
    }
  }
  const catalog =
    key === 'pais' ? COUNTRIES : key === 'tipoIdentificacion' ? COMPANY_DOCUMENTS : null;
  return catalog?.find((o) => o.value === value)?.label ?? value;
}
