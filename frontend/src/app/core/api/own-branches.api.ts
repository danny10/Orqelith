import { LOCAL_ERROR_PRESENTATION } from '../interceptors/error.interceptor';
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpContext } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { OwnBranchesPage } from './own-branches.contracts';
@Injectable({ providedIn: 'root' })
export class OwnBranchesApi {
  private readonly http = inject(HttpClient);
  list(pagina: number, tamanoPagina = 25) {
    return this.http.get<OwnBranchesPage>(
      `${environment.authApi}/api/estructura/sucursales/propias`,
      {
        params: { pagina, tamanoPagina },
        context: new HttpContext().set(LOCAL_ERROR_PRESENTATION, true),
      },
    );
  }
}
