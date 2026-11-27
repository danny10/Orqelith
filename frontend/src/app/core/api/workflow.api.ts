import { LOCAL_ERROR_PRESENTATION } from '../interceptors/error.interceptor';
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpContext } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import type {
  ApprovalRequest,
  ResolveRequest,
  Reviewer,
  Rule,
  SaveRule,
  SubmitRequest,
  WorkflowPage,
} from './workflow.contracts';
@Injectable({ providedIn: 'root' })
export class WorkflowApi {
  private localContext() {
    return new HttpContext().set(LOCAL_ERROR_PRESENTATION, true);
  }
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.authApi}/api/flujos`;
  rules(pagina: number, busqueda = '', tamanoPagina = 50) {
    return this.http.get<WorkflowPage<Rule>>(`${this.url}/reglas`, {
      params: { pagina, busqueda, tamanoPagina },
      context: this.localContext(),
    });
  }
  requests(pagina: number, busqueda = '', estado = '', tamanoPagina = 50) {
    return this.http.get<WorkflowPage<ApprovalRequest>>(`${this.url}/solicitudes`, {
      params: { pagina, busqueda, estado, tamanoPagina },
      context: this.localContext(),
    });
  }
  reviewers(pagina: number, tamanoPagina = 50) {
    return this.http.get<WorkflowPage<Reviewer>>(`${this.url}/responsables`, {
      params: { pagina, tamanoPagina },
      context: this.localContext(),
    });
  }
  saveRule(dto: SaveRule) {
    return this.http.put<Rule>(`${this.url}/reglas`, dto, { context: this.localContext() });
  }
  submit(dto: SubmitRequest) {
    return this.http.post<ApprovalRequest>(`${this.url}/solicitudes`, dto, {
      context: this.localContext(),
    });
  }
  decide(id: string, dto: ResolveRequest) {
    return this.http.put<ApprovalRequest>(
      `${this.url}/solicitudes/${encodeURIComponent(id)}/decision`,
      dto,
      { context: this.localContext() },
    );
  }
}
