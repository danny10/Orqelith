import { localErrorContext } from '../interceptors/local-error-context';
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { OwnBranchesPage } from './own-branches.contracts';
@Injectable({ providedIn: 'root' })
export class OwnBranchesApi {
  private readonly http = inject(HttpClient);
  list(pagina: number, tamanoPagina = 25) {
    return this.http.post<OwnBranchesPage>(
      `${environment.authApi}/api/estructura/sucursales/propias/listar`,
      { pagina, tamanoPagina },
      {
        context: localErrorContext(),
      },
    );
  }
}
