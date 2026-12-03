import { localErrorContext } from '../interceptors/local-error-context';
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';

import { CreateUnit, UpdateUnit, Unit, UnitsPage, UnitType } from './structure.contracts';

@Injectable({ providedIn: 'root' })
export class StructureApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.authApi}/api/estructura/unidades`;
  list(tipo: UnitType, pagina: number, tamanoPagina = 50) {
    return this.http.post<UnitsPage>(
      `${this.url}/listar`,
      { tipo, pagina, tamanoPagina },
      {
        context: localErrorContext(),
      },
    );
  }
  create(dto: CreateUnit) {
    return this.http.post<Unit>(this.url, dto, { context: localErrorContext() });
  }
  update(id: string, dto: UpdateUnit) {
    return this.http.patch<Unit>(`${this.url}/${encodeURIComponent(id)}`, dto, {
      context: localErrorContext(),
    });
  }
}
