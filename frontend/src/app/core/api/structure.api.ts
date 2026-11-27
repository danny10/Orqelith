import { LOCAL_ERROR_PRESENTATION } from '../interceptors/error.interceptor';
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpContext } from '@angular/common/http';
import { environment } from '../../../environments/environment';

import { CreateUnit, UpdateUnit, Unit, UnitsPage, UnitType } from './structure.contracts';

@Injectable({ providedIn: 'root' })
export class StructureApi {
  private localContext() {
    return new HttpContext().set(LOCAL_ERROR_PRESENTATION, true);
  }
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.authApi}/api/estructura/unidades`;
  list(tipo: UnitType, pagina: number, tamanoPagina = 50) {
    return this.http.get<UnitsPage>(this.url, {
      params: { tipo, pagina, tamanoPagina },
      context: this.localContext(),
    });
  }
  create(dto: CreateUnit) {
    return this.http.post<Unit>(this.url, dto, { context: this.localContext() });
  }
  update(id: string, dto: UpdateUnit) {
    return this.http.put<Unit>(`${this.url}/${encodeURIComponent(id)}`, dto, {
      context: this.localContext(),
    });
  }
}
