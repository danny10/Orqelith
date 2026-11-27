import { LOCAL_ERROR_PRESENTATION } from '../interceptors/error.interceptor';
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpContext } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { BranchAssignmentPage, UpdateBranchAssignment } from './branch-assignment.contracts';
@Injectable({ providedIn: 'root' })
export class BranchAssignmentApi {
  private localContext() {
    return new HttpContext().set(LOCAL_ERROR_PRESENTATION, true);
  }
  private readonly http = inject(HttpClient);
  private url(branch: string) {
    return `${environment.authApi}/api/estructura/sucursales/${encodeURIComponent(branch)}/asignaciones`;
  }
  list(branch: string, pagina: number, tamanoPagina = 25) {
    return this.http.get<BranchAssignmentPage>(this.url(branch), {
      params: { pagina, tamanoPagina },
      context: this.localContext(),
    });
  }
  update(branch: string, user: string, dto: UpdateBranchAssignment) {
    return this.http.put<void>(`${this.url(branch)}/${encodeURIComponent(user)}`, dto, {
      context: this.localContext(),
    });
  }
}
