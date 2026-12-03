import { localErrorContext } from '../interceptors/local-error-context';
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ModuleAdmissionChange, ModuleContext } from './module-catalog.contracts';

@Injectable({ providedIn: 'root' })
export class ModuleCatalogApi {
  private readonly http = inject(HttpClient);

  current(): Observable<ModuleContext> {
    return this.http.get<ModuleContext>(`${environment.authApi}/api/modulos/actual`, {
      context: localErrorContext(),
    });
  }
  setAdmission(code: string, change: ModuleAdmissionChange): Observable<void> {
    return this.http.patch<void>(
      `${environment.authApi}/api/modulos/${encodeURIComponent(code)}/admision`,
      change,
      { context: localErrorContext() },
    );
  }
}
