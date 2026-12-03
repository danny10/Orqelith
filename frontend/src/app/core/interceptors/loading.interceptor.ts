import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { finalize } from 'rxjs';
import { LoadingStore } from '../auth/loading.store';

import { isBackgroundRequest } from './background-request';

export const loadingInterceptor: HttpInterceptorFn = (request, next) => {
  if (isBackgroundRequest(request.method, request.url)) return next(request);
  const store = inject(LoadingStore);
  store.start();
  return next(request).pipe(finalize(() => store.stop()));
};
