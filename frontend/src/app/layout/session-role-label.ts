/** Display only: the backend remains responsible for authorization. */
export function formatSessionRoles(roles: readonly string[]): string {
  const labels = [...new Set(roles.map((role) => role.trim()).filter(Boolean))].map((role) =>
    role.replace(/([a-záéíóúñ0-9])([A-ZÁÉÍÓÚÑ])/g, '$1 $2'),
  );
  return labels.join(' · ') || 'Sin rol asignado';
}
