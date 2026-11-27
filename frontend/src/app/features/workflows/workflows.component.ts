import { IconComponent } from '../../shared/ui/icon.component';
import { CatalogSelectComponent } from '../../shared/ui/catalog-select.component';
import { PaginationComponent } from '../../shared/ui/pagination.component';
import { readPageSize, validPageSize, writePageSize } from '../../shared/ui/page-preferences';
import { StatusPillComponent } from '../../shared/ui/status-pill.component';
import { MatDialogModule } from '@angular/material/dialog';
import { DraftDialogDirective } from '../../shared/ui/draft-dialog.directive';
import { OperationNoticeComponent } from '../../shared/ui/operation-notice.component';
import { foregroundRefreshEvents } from '../../shared/ui/foreground-refresh';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { forkJoin, Observable } from 'rxjs';
import { collectReviewers } from '../../core/api/workflow-reviewers';
import { SessionStore } from '../../core/auth/session.store';
import { AuthTokens } from '../../core/api/contracts';
import { WorkflowApi } from '../../core/api/workflow.api';
import {
  admitsWorkflowRequests,
  canReissue,
  allowedDecisions,
  canRequestRule,
  canReassignReviewer,
  validReviewers,
  ApprovalRequest,
  Decision,
  matchesWorkflowPage,
  Reviewer,
  Rule,
  sameId,
  WorkflowPage,
  workflowAccess,
} from '../../core/api/workflow.contracts';
import { problemMessage } from '../../core/api/problem-message';

type DraftBase = { org: string; ctx: string; motivo: string };
type RuleDraft = DraftBase & {
  kind: 'rule';
  codigo: string;
  nombre: string;
  responsableId: string;
  responsableNombre: string;
  segundoResponsableId: string;
  segundoResponsableNombre: string;
  activa: boolean;
  version: string | null;
};
type RequestDraft = DraftBase & {
  kind: 'request';
  id: string;
  rule: Rule;
  titulo: string;
  origin?: ApprovalRequest;
  sent?: boolean;
};
type DecisionDraft = DraftBase & {
  kind: 'decision';
  row: ApprovalRequest;
  accion: Decision;
  responsableId: string;
};
type Draft = RuleDraft | RequestDraft | DecisionDraft;
type State = { rules: WorkflowPage<Rule>; requests: WorkflowPage<ApprovalRequest> };
@Component({
  selector: 'app-workflows',
  standalone: true,
  imports: [
    IconComponent,
    CatalogSelectComponent,
    PaginationComponent,
    StatusPillComponent,
    MatDialogModule,
    DraftDialogDirective,
    OperationNoticeComponent,
    FormsModule,
    MatButtonModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './workflows.component.html',
  styleUrl: './workflows.component.css',
})
export class WorkflowsComponent {
  private readonly session = inject(SessionStore);
  private readonly api = inject(WorkflowApi);
  private readonly destroy = inject(DestroyRef);
  readonly access = computed(() => workflowAccess(this.session.tokens()));
  ruleSearch = '';
  requestSearch = '';
  requestStatus = '';
  private readonly filters = signal({ rules: '', requests: '', status: '' });
  readonly rulePage = signal(1);
  readonly requestPage = signal(1);
  readonly ruleSize = signal(readPageSize('workflow-rules', 50));
  readonly requestSize = signal(readPageSize('workflow-requests', 50));
  readonly statusOptions = [
    { value: 'pendiente', label: 'Pendiente' },
    { value: 'aprobada', label: 'Aprobada' },
    { value: 'rechazada', label: 'Rechazada' },
    { value: 'cancelada', label: 'Cancelada' },
  ];
  resetFilters() {
    this.ruleSearch = this.requestSearch = this.requestStatus = '';
    this.applyFilters();
  }
  resize(kind: 'rules' | 'requests', size: number) {
    if (!validPageSize(size) || this.saving() || this.activeDraft()) return;
    const target = kind === 'rules' ? this.ruleSize : this.requestSize;
    const page = kind === 'rules' ? this.rulePage : this.requestPage;
    writePageSize(kind === 'rules' ? 'workflow-rules' : 'workflow-requests', size);
    page.set(1);
    target.set(size);
  }
  goPage(kind: 'rules' | 'requests', page: number) {
    if (this.saving() || page < 1 || page > 10000 || this.activeDraft()) return;
    (kind === 'rules' ? this.rulePage : this.requestPage).set(page);
  }
  private readonly retryDraft = signal<RequestDraft | null>(null);
  readonly resumable = computed(() => {
    const d = this.retryDraft();
    return d &&
      this.access().request &&
      !this.session.contextChanging() &&
      sameId(d.org, this.session.organizationId()) &&
      sameId(d.ctx, this.session.contextId())
      ? d
      : null;
  });
  resumeRequest() {
    const d = this.resumable();
    if (d && !this.saving() && !this.activeDraft()) {
      this.retryDraft.set(null);
      this.draft.set(d);
    }
  }
  dismiss() {
    const d = this.draft();
    if (d?.kind === 'request' && d.sent) this.retryDraft.set(d);
    this.draft.set(null);
  }
  private readonly refresh = signal(0);
  private readonly loaded = signal<{
    org: string;
    ctx: string;
    tokens: AuthTokens;
    pages: string;
    data: State | null;
    error: string;
  } | null>(null);
  private readonly draft = signal<Draft | null>(null);
  private readonly feedback = signal<{
    org: string;
    ctx: string;
    text: string;
    error: boolean;
  } | null>(null);
  readonly saving = signal(false);
  readonly view = computed(() => {
    const x = this.loaded();
    return x &&
      !this.session.contextChanging() &&
      sameId(x.org, this.session.organizationId()) &&
      sameId(x.ctx, this.session.contextId()) &&
      x.tokens === this.session.tokens() &&
      x.pages === this.pages()
      ? x
      : null;
  });
  readonly activeDraft = computed(() => {
    const d = this.draft();
    return d &&
      this.access().access &&
      !this.session.contextChanging() &&
      sameId(d.org, this.session.organizationId()) &&
      sameId(d.ctx, this.session.contextId())
      ? d
      : null;
  });
  private readonly reviewerLoad = signal<{
    org: string;
    ctx: string;
    tokens: AuthTokens;
    items: readonly Reviewer[];
    error: string;
  } | null>(null);
  private readonly reviewerRevision = signal(0);
  readonly needsReviewers = computed(() => {
    const d = this.activeDraft();
    return !!d && (d.kind === 'rule' || (d.kind === 'decision' && d.accion === 'reasignar'));
  });
  readonly reviewerResult = computed(() => {
    const r = this.reviewerLoad();
    return r &&
      this.needsReviewers() &&
      sameId(r.org, this.session.organizationId()) &&
      sameId(r.ctx, this.session.contextId()) &&
      r.tokens === this.session.tokens()
      ? r
      : null;
  });
  retryReviewers() {
    this.reviewerLoad.set(null);
    this.reviewerRevision.update((n) => n + 1);
  }
  readonly message = computed(() => {
    const m = this.feedback();
    return m &&
      !this.session.contextChanging() &&
      sameId(m.org, this.session.organizationId()) &&
      sameId(m.ctx, this.session.contextId())
      ? m
      : null;
  });
  private pages() {
    return JSON.stringify([
      this.rulePage(),
      this.requestPage(),
      this.ruleSize(),
      this.requestSize(),
      this.filters(),
    ]);
  }
  applyFilters() {
    if (this.saving() || this.activeDraft()) return;
    this.rulePage.set(1);
    this.requestPage.set(1);
    this.filters.set({
      rules: this.ruleSearch.trim(),
      requests: this.requestSearch.trim(),
      status: this.requestStatus,
    });
  }
  constructor() {
    effect(() => {
      const d = this.draft();
      if (d && !this.activeDraft()) this.draft.set(null);
      const retry = this.retryDraft();
      if (retry && !this.resumable()) this.retryDraft.set(null);
    });
    effect((onCleanup) => {
      this.reviewerRevision();
      const needed = this.needsReviewers(),
        org = this.session.organizationId(),
        ctx = this.session.contextId(),
        tokens = this.session.tokens();
      this.reviewerLoad.set(null);
      if (
        !needed ||
        !org ||
        !ctx ||
        !tokens ||
        !this.access().admin ||
        this.session.contextChanging()
      )
        return;
      const sub = collectReviewers((page) => this.api.reviewers(page, 100), org, ctx).subscribe({
        next: (items) => this.reviewerLoad.set({ org, ctx, tokens, items, error: '' }),
        error: (e: unknown) =>
          this.reviewerLoad.set({ org, ctx, tokens, items: [], error: problemMessage(e) }),
      });
      onCleanup(() => sub.unsubscribe());
    });
    foregroundRefreshEvents()
      .pipe(takeUntilDestroyed(this.destroy))
      .subscribe(() => {
        if (!this.saving() && !this.activeDraft()) this.refresh.update((n) => n + 1);
      });
    effect((onCleanup) => {
      this.refresh();
      const org = this.session.organizationId(),
        ctx = this.session.contextId(),
        tokens = this.session.tokens(),
        pages = this.pages();
      const rp = this.rulePage(),
        sp = this.requestPage(),
        access = this.access(),
        filters = this.filters();
      if (!org || !ctx || !tokens || this.session.contextChanging() || !access.access) return;
      const set = (data: State | null, error: string) =>
        this.loaded.set({ org, ctx, tokens, pages, data, error });
      const sub = forkJoin({
        rules: this.api.rules(rp, filters.rules, this.ruleSize()),
        requests: this.api.requests(sp, filters.requests, filters.status, this.requestSize()),
      }).subscribe({
        next: (data) =>
          set(
            matchesWorkflowPage(data.rules, org, ctx, rp) &&
              matchesWorkflowPage(data.requests, org, ctx, sp)
              ? data
              : null,
            matchesWorkflowPage(data.rules, org, ctx, rp) &&
              matchesWorkflowPage(data.requests, org, ctx, sp)
              ? ''
              : 'Respuesta de otro contexto.',
          ),
        error: (e: unknown) => set(null, problemMessage(e)),
      });
      onCleanup(() => sub.unsubscribe());
    });
  }
  reload() {
    this.refresh.update((x) => x + 1);
  }
  private base(): DraftBase | null {
    const org = this.session.organizationId(),
      ctx = this.session.contextId();
    return org && ctx && !this.session.contextChanging() && !this.saving()
      ? { org, ctx, motivo: '' }
      : null;
  }
  beginRule(rule?: Rule) {
    const b = this.base();
    if (!b || !this.access().admin || !this.view()?.data) return;
    this.feedback.set(null);
    this.draft.set({
      ...b,
      kind: 'rule',
      codigo: rule?.codigo ?? '',
      nombre: rule?.nombre ?? '',
      responsableId: rule?.responsableId ?? '',
      responsableNombre: rule?.responsableNombre ?? '',
      segundoResponsableId: rule?.segundoResponsableId ?? '',
      segundoResponsableNombre: rule?.segundoResponsableNombre ?? '',
      activa: rule?.activa ?? true,
      version: rule?.version ?? null,
    });
  }
  readonly admitsRequests = computed(() => admitsWorkflowRequests(this.view()?.data?.rules));
  canSubmit(rule: Rule) {
    return (
      this.admitsRequests() &&
      this.access().request &&
      canRequestRule(rule, this.session.tokens()?.userId)
    );
  }
  beginRequest(rule: Rule) {
    const b = this.base();
    if (!b || !this.canSubmit(rule)) return;
    this.feedback.set(null);
    this.draft.set({ ...b, kind: 'request', id: crypto.randomUUID(), rule, titulo: '' });
  }
  reissueRule(row: ApprovalRequest) {
    const rule = this.view()?.data?.rules.items.find((r) => r.codigo === row.reglaCodigo);
    return canReissue(row, this.session.tokens()?.userId) && rule && this.canSubmit(rule)
      ? rule
      : null;
  }
  beginReissue(row: ApprovalRequest) {
    const b = this.base(),
      rule = this.reissueRule(row);
    if (!b || !rule) return;
    this.feedback.set(null);
    this.draft.set({
      ...b,
      kind: 'request',
      id: crypto.randomUUID(),
      rule,
      titulo: row.titulo,
      origin: row,
    });
  }
  decisions(row: ApprovalRequest) {
    return allowedDecisions(row, this.session.tokens()?.userId ?? '', this.access());
  }
  beginDecision(row: ApprovalRequest, accion: Decision) {
    const b = this.base();
    if (!b || !this.decisions(row).includes(accion)) return;
    this.feedback.set(null);
    this.draft.set({ ...b, kind: 'decision', row, accion, responsableId: '' });
  }
  edit(
    field: 'codigo' | 'nombre' | 'responsableId' | 'segundoResponsableId' | 'titulo' | 'motivo',
    value: string,
  ) {
    if (!this.saving())
      this.draft.update((d) =>
        d && !(d.kind === 'request' && d.sent) ? { ...d, [field]: value } : d,
      );
  }
  active(value: boolean) {
    if (!this.saving())
      this.draft.update((d) => (d?.kind === 'rule' ? { ...d, activa: value } : d));
  }
  cancel() {
    if (!this.saving()) this.dismiss();
  }
  valid(d: Draft) {
    if (this.needsReviewers() && (!this.reviewerResult() || this.reviewerResult()?.error))
      return false;
    if (d.motivo.trim().length < 5 || d.motivo.length > 500) return false;
    if (d.kind === 'rule')
      return (
        !!this.view()?.data &&
        (!d.version ||
          !!this.view()?.data?.rules.items.some(
            (r) => r.codigo === d.codigo && r.version === d.version,
          )) &&
        this.access().admin &&
        /^[A-Za-z0-9][A-Za-z0-9_-]{0,39}$/.test(d.codigo.trim()) &&
        d.nombre.trim().length > 0 &&
        d.nombre.length <= 180 &&
        validReviewers(d.responsableId, d.segundoResponsableId)
      );
    if (d.kind === 'request' && d.sent)
      return this.access().request && d.titulo.trim().length > 0 && d.titulo.length <= 180;
    if (d.kind === 'request')
      return (
        !!this.view()?.data?.rules.items.some(
          (r) => r.codigo === d.rule.codigo && r.version === d.rule.version,
        ) &&
        this.canSubmit(d.rule) &&
        (!d.origin ||
          !!this.view()?.data?.requests.items.some(
            (row) =>
              sameId(row.id, d.origin?.id) &&
              row.version === d.origin?.version &&
              canReissue(row, this.session.tokens()?.userId),
          )) &&
        d.titulo.trim().length > 0 &&
        d.titulo.length <= 180
      );
    return (
      !!this.view()?.data?.requests.items.find(
        (row) => sameId(row.id, d.row.id) && row.version === d.row.version,
      ) &&
      this.decisions(d.row).includes(d.accion) &&
      (d.accion !== 'reasignar' || canReassignReviewer(d.row, d.responsableId))
    );
  }
  reviewerOptions(
    selected: string,
    label: string | null | undefined,
    excluded = '',
  ): { value: string; label: string }[] {
    const options = (this.reviewerResult()?.items ?? [])
      .filter((p) => !sameId(p.usuarioId, excluded))
      .map((p) => ({
        value: p.usuarioId,
        label: `${p.nombre} · ${p.rol === 'AdministradorEmpresa' ? 'Administrador Empresa' : p.rol}`,
      }));
    if (selected && !options.some((o) => sameId(o.value, selected)) && !sameId(selected, excluded))
      options.unshift({ value: selected, label: label || 'Selección actual' });
    return options;
  }
  selectReviewer(field: 'responsableId' | 'segundoResponsableId', id: string) {
    if (this.saving()) return;
    const label = this.reviewerResult()?.items.find((p) => sameId(p.usuarioId, id))?.nombre ?? '';
    this.draft.update((d) => {
      if (!d || d.kind === 'request') return d;
      if (d.kind === 'decision') return field === 'responsableId' ? { ...d, responsableId: id } : d;
      return field === 'responsableId'
        ? {
            ...d,
            responsableId: id,
            responsableNombre: label,
            ...(sameId(id, d.segundoResponsableId)
              ? { segundoResponsableId: '', segundoResponsableNombre: '' }
              : {}),
          }
        : { ...d, segundoResponsableId: id, segundoResponsableNombre: label };
    });
  }
  save() {
    const d = this.activeDraft();
    if (!d || !this.valid(d) || this.saving()) return;
    const common = { organizacionId: d.org, contextoId: d.ctx, motivo: d.motivo.trim() };
    let op: Observable<Rule | ApprovalRequest>;
    if (d.kind === 'rule')
      op = this.api.saveRule({
        ...common,
        codigo: d.codigo.trim(),
        nombre: d.nombre.trim(),
        responsableId: d.responsableId,
        segundoResponsableId: d.segundoResponsableId || null,
        activa: d.activa,
        version: d.version,
      });
    else if (d.kind === 'request')
      op = this.api.submit({
        ...common,
        id: d.id,
        reglaCodigo: d.rule.codigo,
        reglaVersion: d.rule.version,
        titulo: d.titulo.trim(),
        ...(d.origin ? { origenSolicitudId: d.origin.id, origenVersion: d.origin.version } : {}),
      });
    else
      op = this.api.decide(d.row.id, {
        ...common,
        version: d.row.version,
        accion: d.accion,
        responsableId: d.accion === 'reasignar' ? d.responsableId : null,
      });
    if (d.kind === 'request') this.draft.set({ ...d, sent: true });
    this.saving.set(true);
    this.feedback.set(null);
    const finish = (error: boolean, text: string) => {
      this.saving.set(false);
      if (
        !sameId(d.org, this.session.organizationId()) ||
        !sameId(d.ctx, this.session.contextId()) ||
        this.session.contextChanging()
      )
        return;
      if (!error) {
        this.draft.set(null);
        if (d.kind === 'request' && this.retryDraft()?.id === d.id) this.retryDraft.set(null);
      }
      this.feedback.set({ org: d.org, ctx: d.ctx, error, text });
      this.reload();
    };
    op.pipe(takeUntilDestroyed(this.destroy)).subscribe({
      next: () => finish(false, 'Operación guardada.'),
      error: (e: unknown) => finish(true, problemMessage(e)),
    });
  }
}
