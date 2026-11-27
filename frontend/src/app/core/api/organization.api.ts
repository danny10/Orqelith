import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Organization, Paged, GlobalOrganization } from './contracts';

@Injectable({ providedIn: 'root' })
export class OrganizationApi {
  private readonly http = inject(HttpClient);
  mine(page = 1, size = 20): Observable<Paged<Organization>> {
    return this.http.post<Paged<Organization>>(`${environment.authApi}/api/organizaciones/mias`, {
      pagina: page,
      tamanoPagina: size,
      ordenCampo: 'nombre',
      ordenDireccion: 'asc',
    });
  }
  all(page = 1, size = 20): Observable<Paged<GlobalOrganization>> {
    return this.http.post<Paged<GlobalOrganization>>(
      `${environment.authApi}/api/organizaciones/listar`,
      {
        pagina: page,
        tamanoPagina: size,
        ordenCampo: 'nombre',
        ordenDireccion: 'asc',
        activa: true,
      },
    );
  }
}
