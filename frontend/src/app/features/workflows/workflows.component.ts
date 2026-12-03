import { executeWorkflowDraft } from './workflow-write';
import { prepareWorkflowReview } from './workflow-review';
import { WorkflowReadStore } from './workflow-read.store';
import {
  DraftBase,
  RequestDraft,
  Draft,
  validWorkflowDraft,
  buildReviewerOptions,
  updateDraftReviewer,
} from './workflow-draft';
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
import { EMPTY, finalize, map, switchMap } from 'rxjs';
import { SessionStore } from '../../core/auth/session.store';
import { WorkflowApi } from '../../core/api/workflow.api';
import {
  admitsWorkflowRequests,
  canReissue,
  allowedDecisions,
  canRequestRule,
  ApprovalRequest,
  Decision,
  matchesWorkflowPage,
  Rule,
  sameId,
  workflowAccess,
} from '../../core/api/workflow.contracts';
import { problemMessage } from '../../core/api/problem-message';
import { isWriteConflict, WriteConflict } from '../../shared/ui/write-conflict';
import { ConflictNoticeComponent } from '../../shared/ui/conflict-notice.component';

@Component({
  providers: [WriteConflict],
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
    ConflictNoticeComponent,
    FormsModule,
    MatButtonModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './workflows.component.html',
  styleUrl: './workflows.component.css',
})
export class WorkflowsComponent {
  readonly writeConflict = inject(WriteConflict);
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
  readonly reviewing = signal(false);
  readonly reviewError = signal('');
  private readonly rejectedDetail = signal('');
  readonly resumable = computed(() => {
    const d = this.retryDraft();
    return d &&
      this.access().request &&
      this.writeConflict.isCurrent(d.key) &&
      !this.session.contextChanging() &&
      sameId(d.org, this.session.organizationId()) &&
      sameId(d.ctx, this.session.contextId())
      ? d
      : null;
  });
  resumeRequest() {
    const d = this.resumable();
    if (d && !this.saving() && !this.reviewing() && !this.activeDraft()) {
      this.writeConflict.reset();
      this.retryDraft.set(null);
      this.draft.set(d);
    }
  }
  dismiss() {
    const d = this.draft();
    const conflict = this.writeConflict.blocked();
    if (d?.kind === 'request' && d.sent && !conflict) this.retryDraft.set(d);
    this.writeConflict.reset();
    this.draft.set(null);
    this.reads.reload();
  }
  private readonly draft = signal<Draft | null>(null);
  private readonly feedback = signal<{
    org: string;
    ctx: string;
    text: string;
    error: boolean;
  } | null>(null);
  readonly saving = signal(false);
  readonly activeDraft = computed(() => {
    const d = this.draft();
    return d &&
      this.access().access &&
      this.writeConflict.isCurrent(d.key) &&
      !this.session.contextChanging() &&
      sameId(d.org, this.session.organizationId()) &&
      sameId(d.ctx, this.session.contextId())
      ? d
      : null;
  });
  readonly needsReviewers = computed(() => {
    const d = this.activeDraft();
    return !!d && (d.kind === 'rule' || (d.kind === 'decision' && d.accion === 'reasignar'));
  });
  private readonly reads = new WorkflowReadStore(this.session, this.api, {
    rulePage: this.rulePage,
    requestPage: this.requestPage,
    ruleSize: this.ruleSize,
    requestSize: this.requestSize,
    filters: this.filters,
    access: this.access,
    needsReviewers: this.needsReviewers,
  });
  readonly view = this.reads.view;
  readonly reviewerResult = this.reads.reviewerResult;
  retryReviewers(): void {
    this.reads.retryReviewers();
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
  private pages(): string {
    return this.reads.pages();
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
    foregroundRefreshEvents()
      .pipe(takeUntilDestroyed(this.destroy))
      .subscribe(() => {
        if (!this.saving() && !this.activeDraft()) this.reads.reload();
      });
  }
  reload() {
    this.reads.reload();
  }
  private base(): DraftBase | null {
    const org = this.session.organizationId(),
      ctx = this.session.contextId();
    if (
      !org ||
      !ctx ||
      this.session.contextChanging() ||
      this.saving() ||
      this.reviewing() ||
      this.activeDraft()
    )
      return null;
    const key = this.writeConflict.contextKey();
    if (!key) return null;
    this.writeConflict.reset();
    this.reviewError.set('');
    this.rejectedDetail.set('');
    return { org, ctx, motivo: '', key };
  }
  beginRule(rule?: Rule) {
    const b = this.base();
    const data = this.view()?.data;
    if (!b || !this.access().admin || !data) return;
    if (rule) {
      const latest = data.rules.items.find((entry) => entry.codigo === rule?.codigo);
      if (!latest?.version) {
        this.reload();
        return;
      }
      rule = latest;
    }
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
      original: rule,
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
    if (!this.saving() && !this.reviewing())
      this.draft.update((d) =>
        d && !(d.kind === 'request' && d.sent) ? { ...d, [field]: value } : d,
      );
  }
  active(value: boolean) {
    if (!this.saving() && !this.reviewing())
      this.draft.update((d) => (d?.kind === 'rule' ? { ...d, activa: value } : d));
  }
  cancel() {
    if (!this.saving() && !this.reviewing()) this.dismiss();
  }
  valid(d: Draft) {
    if (this.writeConflict.blocked() || this.reviewing()) return false;
    if (this.needsReviewers() && (!this.reviewerResult() || this.reviewerResult()?.error))
      return false;
    return validWorkflowDraft(
      d,
      this.view()?.data,
      this.access(),
      this.session.tokens()?.userId,
      (rule) => this.canSubmit(rule),
    );
  }
  reviewerOptions(
    selected: string,
    label: string | null | undefined,
    excluded = '',
  ): { value: string; label: string }[] {
    return buildReviewerOptions(this.reviewerResult()?.items ?? [], selected, label, excluded);
  }
  selectReviewer(field: 'responsableId' | 'segundoResponsableId', id: string) {
    if (this.saving() || this.reviewing()) return;
    this.draft.update((draft) =>
      updateDraftReviewer(draft, this.reviewerResult()?.items ?? [], field, id),
    );
  }
  reviewDifferences(): void {
    const d = this.activeDraft();
    if (!d || !this.writeConflict.blocked() || this.saving() || this.reviewing()) return;
    const filters = this.filters(),
      rp = this.rulePage(),
      sp = this.requestPage(),
      pages = this.pages();
    const stillCurrent = () =>
      this.activeDraft() === d &&
      this.writeConflict.isCurrent(d.key) &&
      this.pages() === pages &&
      this.writeConflict.blocked();
    const fail = (message: string) => {
      if (d.kind === 'decision') {
        this.draft.set(null);
        this.writeConflict.inform('No se puede continuar', message, false, () => this.reload());
      } else this.reviewError.set(message);
      return EMPTY;
    };
    this.reviewing.set(true);
    this.reviewError.set('');
    this.reads
      .query(rp, sp, filters)
      .pipe(
        switchMap((data) => {
          if (!stillCurrent()) return EMPTY;
          if (
            !matchesWorkflowPage(data.rules, d.org, d.ctx, rp) ||
            !matchesWorkflowPage(data.requests, d.org, d.ctx, sp)
          )
            return fail('No se pudo verificar el contexto de la consulta.');
          const review = prepareWorkflowReview(
            d,
            data,
            this.access(),
            this.session.tokens()?.userId,
            this.rejectedDetail(),
          );
          if (review.kind === 'blocked') return fail(review.message);
          const { latest, plan } = review;
          return this.writeConflict.review(plan).pipe(map((values) => ({ data, latest, values })));
        }),
        takeUntilDestroyed(this.destroy),
        finalize(() => {
          this.reviewing.set(false);
          this.writeConflict.resumeEditor();
        }),
      )
      .subscribe({
        next: ({ data, latest, values }) => {
          if (!stillCurrent()) return;
          if (!values) {
            if (d.kind === 'decision') this.dismiss();
            return;
          }
          if (latest.kind === 'rule') {
            const name = values.get('name')?.[0];
            const configuration = values.get('configuration');
            const first = configuration?.[0],
              second = configuration?.[1],
              active = configuration?.[2];
            if (
              typeof name !== 'string' ||
              typeof first !== 'string' ||
              typeof second !== 'string' ||
              typeof active !== 'boolean' ||
              !latest.original
            )
              return;
            const source =
              first === latest.original.responsableId &&
              second === (latest.original.segundoResponsableId ?? '')
                ? latest.original
                : latest;
            latest = {
              ...latest,
              nombre: name,
              responsableId: first,
              segundoResponsableId: second,
              activa: active,
              responsableNombre: source.responsableNombre ?? '',
              segundoResponsableNombre: source.segundoResponsableNombre ?? '',
            };
          } else if (
            values.get('intent')?.[0] !== (latest.kind === 'decision' ? latest.accion : 'confirm')
          ) {
            if (latest.kind === 'decision') this.dismiss();
            else
              this.reviewError.set(
                'No se confirmó la operación. Puedes conservar el borrador bloqueado o cancelar.',
              );
            return;
          }
          const tokens = this.session.tokens();
          if (!tokens) return;
          this.reads.acceptReviewedPage(d.org, d.ctx, tokens, pages, data);
          this.draft.set(latest);
          if (
            latest.kind === 'rule' ||
            (latest.kind === 'decision' && latest.accion === 'reasignar')
          )
            this.retryReviewers();
          this.writeConflict.reset();
        },
        error: (error: unknown) => {
          if (stillCurrent()) {
            if (d.kind === 'decision') {
              this.reviewing.set(false);
              this.writeConflict.reject(
                problemMessage(error),
                true,
                () => this.reviewDifferences(),
                () => this.dismiss(),
              );
            } else fail(problemMessage(error));
          }
        },
      });
  }
  save() {
    const d = this.activeDraft();
    if (!d || !this.valid(d) || this.saving()) return;
    const op = executeWorkflowDraft(this.api, d);
    if (d.kind === 'request') this.draft.set({ ...d, sent: true });
    this.saving.set(true);
    this.feedback.set(null);
    const finish = (error: boolean, text: string) => {
      this.saving.set(false);
      if (
        !this.writeConflict.isCurrent(d.key) ||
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
    op.pipe(
      takeUntilDestroyed(this.destroy),
      finalize(() => this.saving.set(false)),
    ).subscribe({
      next: () => finish(false, 'Operación guardada.'),
      error: (e: unknown) => {
        const same =
          this.writeConflict.isCurrent(d.key) &&
          sameId(d.org, this.session.organizationId()) &&
          sameId(d.ctx, this.session.contextId()) &&
          !this.session.contextChanging();
        if (same && d.kind === 'decision' && isWriteConflict(e) && this.activeDraft()) {
          this.saving.set(false);
          this.rejectedDetail.set(problemMessage(e));
          this.writeConflict.prepare(() => this.reviewDifferences());
          return;
        }
        if (
          same &&
          this.writeConflict.report(e, !!this.activeDraft(), undefined, () =>
            this.reviewDifferences(),
          )
        ) {
          this.saving.set(false);
          this.rejectedDetail.set(problemMessage(e));
          if (d.kind === 'request' && this.retryDraft()?.id === d.id) this.retryDraft.set(null);
        } else finish(true, problemMessage(e));
      },
    });
  }
}
