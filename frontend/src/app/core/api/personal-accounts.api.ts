import { LOCAL_ERROR_PRESENTATION } from '../interceptors/error.interceptor';
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpContext } from '@angular/common/http';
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
  private localContext() {
    return new HttpContext().set(LOCAL_ERROR_PRESENTATION, true);
  }
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.authApi}/api/personal/cuentas`;
  list(pagina: number, busqueda: string, tamanoPagina = 20) {
    return this.http.get<Paged<PersonalAccount>>(this.url, {
      params: { pagina, busqueda, tamanoPagina },
      context: this.localContext(),
    });
  }
  create(usuario: ProvisionUser, motivo: string) {
    return this.http.post<PersonalAccount>(
      this.url,
      { usuario, motivo },
      { context: this.localContext() },
    );
  }
  state(id: string, activo: boolean, version: string, motivo: string) {
    return this.http.put<PersonalAccount>(
      `${this.url}/${encodeURIComponent(id)}/estado`,
      { activo, version, motivo },
      { context: this.localContext() },
    );
  }
}
