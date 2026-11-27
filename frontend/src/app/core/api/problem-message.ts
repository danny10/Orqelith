import { HttpErrorResponse } from '@angular/common/http';
export function problemMessage(
  err: unknown,
  fallback = 'No fue posible completar la operación. Intenta nuevamente.',
): string {
  if (!(err instanceof HttpErrorResponse)) return fallback;
  if (err.status === 0) return 'No fue posible conectar con el servidor.';
  if (err.status < 400 || err.status >= 500) return fallback;
  const detail: unknown = err.error?.detail;
  if (typeof detail === 'string' && detail.trim()) return detail;
  const validation: unknown = err.error?.errors;
  if (validation && typeof validation === 'object') {
    const messages = Object.values(validation).flatMap((value) =>
      Array.isArray(value)
        ? value.filter((m): m is string => typeof m === 'string' && !!m.trim())
        : [],
    );
    if (messages.length) return messages.slice(0, 3).join(' · ');
  }
  if (err.status === 429) return 'Demasiadas solicitudes. Intenta más tarde.';
  if (err.status === 403) return 'No tienes autorización para esta acción.';
  if (err.status === 409)
    return 'Los datos cambiaron. Actualiza la información antes de continuar.';
  return fallback;
}
