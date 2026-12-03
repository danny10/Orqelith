import { localErrorContext } from '../interceptors/local-error-context';
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { BranchAssignmentPage, UpdateBranchAssignment } from './branch-assignment.contracts';
@Injectable({ providedIn: 'root' })
export class BranchAssignmentApi {
  private readonly http = inject(HttpClient);
  private url(branch: string) {
    return `${environment.authApi}/api/estructura/sucursales/${encodeURIComponent(branch)}/asignaciones`;
  }
  list(branch: string, pagina: number, tamanoPagina = 25) {
    return this.http.post<BranchAssignmentPage>(
      `${this.url(branch)}/listar`,
      { pagina, tamanoPagina },
      {
        context: localErrorContext(),
      },
    );
  }
  update(branch: string, user: string, dto: UpdateBranchAssignment) {
    return this.http.patch<void>(`${this.url(branch)}/${encodeURIComponent(user)}`, dto, {
      context: localErrorContext(),
    });
  }
}
