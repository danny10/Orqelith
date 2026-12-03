import { localErrorContext } from '../interceptors/local-error-context';
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { Paged } from './contracts';
import { ProvisionUser } from './organization-management.contracts';

export interface PersonalAccount {
  usuarioId: string;
  nombreCompleto: string;
  email: string | null;
  activo: boolean;
  cambioContrasenaPendiente: boolean;
  version: string | null;
}
@Injectable({ providedIn: 'root' })
export class PersonalAccountsApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.authApi}/api/personal/cuentas`;
  list(pagina: number, busqueda: string, tamanoPagina = 20) {
    return this.http.post<Paged<PersonalAccount>>(
      `${this.url}/listar`,
      { pagina, busqueda, tamanoPagina },
      {
        context: localErrorContext(),
      },
    );
  }
  create(usuario: ProvisionUser, motivo: string) {
    return this.http.post<PersonalAccount>(
      this.url,
      { usuario, motivo },
      { context: localErrorContext() },
    );
  }
  state(id: string, activo: boolean, version: string, motivo: string) {
    return this.http.patch<PersonalAccount>(
      `${this.url}/${encodeURIComponent(id)}/estado`,
      { activo, version, motivo },
      { context: localErrorContext() },
    );
  }
}
