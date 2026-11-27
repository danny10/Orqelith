import { PaginationComponent } from '../../shared/ui/pagination.component';
import { readPageSize, validPageSize, writePageSize } from '../../shared/ui/page-preferences';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  signal,
  untracked,
} from '@angular/core';
import { catchError, EMPTY, exhaustMap, filter, merge, of, tap } from 'rxjs';
import { foregroundRefreshEvents } from '../../shared/ui/foreground-refresh';
import { MatButtonModule } from '@angular/material/button';
import { SessionStore } from '../../core/auth/session.store';
import { AuthTokens } from '../../core/api/contracts';
import { OwnBranchesApi } from '../../core/api/own-branches.api';
import { matchesOwnBranches, OwnBranchesPage } from '../../core/api/own-branches.contracts';
import { problemMessage } from '../../core/api/problem-message';

type View = { kind: 'ready'; data: OwnBranchesPage } | { kind: 'error'; message: string };
@Component({
  selector: 'app-own-branches',
  standalone: true,
  imports: [MatButtonModule, PaginationComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (visible()) {
      <section aria-labelledby="own-branches-heading" class="branch-panel">
        <h2 id="own-branches-heading">Mis sucursales asignadas</h2>
        <p>Asignaciones vigentes en la organización actual. No conceden permisos adicionales de negocio.</p>
        @if (view(); as current) {
          @if (current.kind === 'error') {
            <p class="form-error" role="alert">{{ current.message }}</p>
            <button mat-stroked-button type="button" (click)="reload()">Reintentar consulta</button>
          } @else {
            @if (current.data.sucursales.length === 0) {
              <p role="status">No hay sucursales asignadas en esta página.</p>
            } @else {
              <div class="table-wrap" tabindex="0"><table class="orq-data-table" aria-label="Sucursales asignadas"><thead><tr><th>Código</th><th>Nombre</th></tr></thead><tbody>@for(branch of current.data.sucursales;track branch.id){<tr><td>{{branch.codigo}}</td><td>{{branch.nombre}}</td></tr>}</tbody></table></div>
            }
            <app-pagination [page]="page()" [pages]="current.data.totalPaginas ?? (page() + (current.data.hayMas ? 1 : 0))" [total]="current.data.totalRegistros ?? null" [size]="pageSize()" [busy]="false" (pageChange)="go($event)" (sizeChange)="resize($event)"/>
          }
        } @else {
          <p role="status">Consultando asignaciones…</p>
        }
      </section>
    }
  `,
  styles: [`.branch-panel { margin-block: 1.5rem; }`],
})
export class OwnBranchesComponent {
  private readonly session = inject(SessionStore);
  private readonly api = inject(OwnBranchesApi);
  private readonly requested = signal<{
    tokens: AuthTokens;
    org: string;
    ctx: string;
    page: number;
  } | null>(null);
  private readonly result = signal<{
    tokens: AuthTokens;
    org: string;
    ctx: string;
    page: number;
    size: number;
    view: View;
  } | null>(null);
  private readonly refresh = signal(0);
  readonly visible = computed(
    () =>
      !!this.session.organizationId() &&
      !!this.session.contextId() &&
      !this.session.contextChanging() &&
      !this.session.passwordChangeRequired() &&
      this.session.roles().some((role) => role === 'Operador' || role === 'Consulta'),
  );
  readonly pageSize = signal(readPageSize('own-branches'));
  resize(size: number): void {
    if (!validPageSize(size)) return;
    writePageSize('own-branches', size);
    this.go(1);
    this.pageSize.set(size);
  }
  readonly page = computed(() => {
    const requested = this.requested();
    return requested &&
      requested.org === this.session.organizationId() &&
      requested.ctx === this.session.contextId()
      ? requested.page
      : 1;
  });
  readonly view = computed(() => {
    const r = this.result();
    return r &&
      this.visible() &&
      r.tokens === this.session.tokens() &&
      r.org === this.session.organizationId() &&
      r.ctx === this.session.contextId() &&
      r.page === this.page() &&
      r.size === this.pageSize()
      ? r.view
      : null;
  });
  constructor() {
    effect((onCleanup) => {
      this.refresh();
      const org = this.session.organizationId(),
        ctx = this.session.contextId(),
        tokens = this.session.tokens(),
        page = this.page(),
        size = this.pageSize();
      this.result.set(null);
      if (!org || !ctx || !tokens || !this.visible()) return;
      const set = (view: View) => {
        if (
          this.session.tokens() === tokens &&
          this.visible() &&
          this.session.organizationId() === org &&
          this.session.contextId() === ctx &&
          this.page() === page &&
          this.pageSize() === size
        )
          this.result.set({ org, ctx, tokens, page, size, view });
      };
      let lastRequest = 0;
      const sub = untracked(() =>
        merge(
          of(true),
          foregroundRefreshEvents().pipe(
            filter(
              () =>
                this.visible() &&
                this.session.tokens() === tokens &&
                this.session.organizationId() === org &&
                this.session.contextId() === ctx &&
                this.page() === page &&
                Date.now() - lastRequest >= 10_000,
            ),
          ),
        )
          .pipe(
            exhaustMap(() => {
              lastRequest = Date.now();
              return this.api.list(page, size).pipe(
                tap((data) =>
                  set(
                    matchesOwnBranches(data, org, ctx, page, size)
                      ? { kind: 'ready', data }
                      : {
                          kind: 'error',
                          message: 'La respuesta no coincide con el contexto actual.',
                        },
                  ),
                ),
                catchError((error: unknown) => {
                  set({ kind: 'error', message: problemMessage(error) });
                  return EMPTY;
                }),
              );
            }),
          )
          .subscribe(),
      );
      onCleanup(() => sub.unsubscribe());
    });
  }
  go(page: number): void {
    const tokens = this.session.tokens(),
      org = this.session.organizationId(),
      ctx = this.session.contextId();
    if (tokens && org && ctx && this.visible() && page >= 1 && page <= 10000)
      this.requested.set({ tokens, org, ctx, page });
  }
  previous(): void {
    this.go(this.page() - 1);
  }
  next(): void {
    const current = this.view();
    if (current?.kind === 'ready' && current.data.hayMas) this.go(this.page() + 1);
  }
  reload(): void {
    this.result.set(null);
    this.refresh.update((n) => n + 1);
  }
}
