/** Read operations that deliberately avoid the global loading bar. */
export function isBackgroundRequest(method: string, url: string): boolean {
  const path = url.split(/[?#]/, 1)[0] ?? url;
  if (method === 'GET') {
    return /\/api\/(?:auth\/session\/validate|modulos\/actual)$/.test(path);
  }
  if (method !== 'POST') return false;
  return /\/api\/(?:auth\/(?:sessions|session\/activity|refresh)|organizaciones\/(?:mias|listar)|estructura\/(?:unidades|sucursales\/propias|sucursales\/[^/]+\/asignaciones)\/listar|flujos\/(?:reglas|solicitudes|responsables)\/listar|personal\/cuentas\/listar)$/.test(
    path,
  );
}
