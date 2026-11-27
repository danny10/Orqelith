import { HttpErrorResponse, HttpInterceptorFn, HttpContextToken } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { ErrorStore } from '../auth/error.store';
import { problemMessage } from '../api/problem-message';
export const LOCAL_ERROR_PRESENTATION = new HttpContextToken<boolean>(() => false);
export const errorInterceptor: HttpInterceptorFn = (request, next) => {
  const errors = inject(ErrorStore);
  return next(request).pipe(
    catchError((error: unknown) => {
      // Validaciones y renovaciones silenciosas no generan notificaciones visibles.
      // El monitor decide si corresponde cerrar sesion; red temporal no es revocacion.
      const path = request.url.split(/[?#]/, 1)[0] ?? request.url;
      const background = /\/api\/auth\/(session\/(validate|activity)|refresh)$/.test(path);
      if (
        error instanceof HttpErrorResponse &&
        !request.context.get(LOCAL_ERROR_PRESENTATION) &&
        !background &&
        !/\/api\/auth\/(login|register|password\/change)$/.test(path)
      ) {
        const message = problemMessage(
          error,
          error.status >= 500 ? 'El servicio no está disponible.' : `Error HTTP ${error.status}`,
        );
        errors.show(message);
      }
      return throwError(() => error);
    }),
  );
};
