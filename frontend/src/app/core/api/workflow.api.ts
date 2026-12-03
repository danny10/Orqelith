import { localErrorContext } from '../interceptors/local-error-context';
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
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
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.authApi}/api/flujos`;
  rules(pagina: number, busqueda = '', tamanoPagina = 50) {
    return this.http.post<WorkflowPage<Rule>>(
      `${this.url}/reglas/listar`,
      { pagina, busqueda, tamanoPagina },
      {
        context: localErrorContext(),
      },
    );
  }
  requests(pagina: number, busqueda = '', estado = '', tamanoPagina = 50) {
    return this.http.post<WorkflowPage<ApprovalRequest>>(
      `${this.url}/solicitudes/listar`,
      { pagina, busqueda, estado, tamanoPagina },
      {
        context: localErrorContext(),
      },
    );
  }
  reviewers(pagina: number, tamanoPagina = 50) {
    return this.http.post<WorkflowPage<Reviewer>>(
      `${this.url}/responsables/listar`,
      { pagina, tamanoPagina },
      {
        context: localErrorContext(),
      },
    );
  }
  saveRule(dto: SaveRule) {
    return dto.version === null
      ? this.http.post<Rule>(`${this.url}/reglas`, dto, { context: localErrorContext() })
      : this.http.patch<Rule>(`${this.url}/reglas`, dto, { context: localErrorContext() });
  }
  submit(dto: SubmitRequest) {
    return this.http.post<ApprovalRequest>(`${this.url}/solicitudes`, dto, {
      context: localErrorContext(),
    });
  }
  decide(id: string, dto: ResolveRequest) {
    return this.http.put<ApprovalRequest>(
      `${this.url}/solicitudes/${encodeURIComponent(id)}/decision`,
      dto,
      { context: localErrorContext() },
    );
  }
}
