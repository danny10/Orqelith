import { HttpContext } from '@angular/common/http';
import { LOCAL_ERROR_PRESENTATION } from './error.interceptor';

/** A fresh request context: HttpContext is mutable and must never be shared. */
export function localErrorContext(): HttpContext {
  return new HttpContext().set(LOCAL_ERROR_PRESENTATION, true);
}
