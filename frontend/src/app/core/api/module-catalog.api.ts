import { LOCAL_ERROR_PRESENTATION } from '../interceptors/error.interceptor';
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpContext } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ModuleAdmissionChange, ModuleContext } from './module-catalog.contracts';

@Injectable({ providedIn: 'root' })
export class ModuleCatalogApi {
  private localContext() {
    return new HttpContext().set(LOCAL_ERROR_PRESENTATION, true);
  }
  private readonly http = inject(HttpClient);

  current(): Observable<ModuleContext> {
    return this.http.get<ModuleContext>(`${environment.authApi}/api/modulos/actual`, {
      context: this.localContext(),
    });
  }
  setAdmission(code: string, change: ModuleAdmissionChange): Observable<void> {
    return this.http.put<void>(
      `${environment.authApi}/api/modulos/${encodeURIComponent(code)}/admision`,
      change,
      { context: this.localContext() },
    );
  }
}
