import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { finalize } from 'rxjs';
import { LoadingStore } from '../auth/loading.store';

/** Background session checks and the paged sessions list never affect the global loading bar. */
export const loadingInterceptor: HttpInterceptorFn = (request, next) => {
  const path = request.url.split(/[?#]/, 1)[0] ?? request.url;
  const backgroundValidation =
    request.method === 'GET' && path.endsWith('/api/auth/session/validate');
  const sessionsList = request.method === 'POST' && path.endsWith('/api/auth/sessions');
  const organizationsList =
    request.method === 'POST' &&
    (path.endsWith('/api/organizaciones/mias') || path.endsWith('/api/organizaciones/listar'));

  const administrativeLists =
    request.method === 'GET' &&
    /\/api\/(?:estructura\/unidades|estructura\/sucursales\/propias|estructura\/sucursales\/[^/]+\/asignaciones|flujos\/(?:reglas|solicitudes|responsables)|modulos\/actual|personal\/cuentas)$/.test(
      path,
    );
  const backgroundActivity =
    request.method === 'POST' && path.endsWith('/api/auth/session/activity');
  const backgroundRefresh = request.method === 'POST' && path.endsWith('/api/auth/refresh');
  if (
    backgroundValidation ||
    backgroundActivity ||
    backgroundRefresh ||
    sessionsList ||
    organizationsList ||
    administrativeLists
  ) {
    return next(request);
  }

  const store = inject(LoadingStore);
  store.start();
  return next(request).pipe(finalize(() => store.stop()));
};
