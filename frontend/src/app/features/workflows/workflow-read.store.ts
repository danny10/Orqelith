import { computed, effect, Signal, signal } from '@angular/core';
import { forkJoin } from 'rxjs';
import { SessionStore } from '../../core/auth/session.store';
import { AuthTokens } from '../../core/api/contracts';
import { WorkflowApi } from '../../core/api/workflow.api';
import { collectReviewers } from '../../core/api/workflow-reviewers';
import {
  matchesWorkflowPage,
  Reviewer,
  sameId,
  workflowAccess,
} from '../../core/api/workflow.contracts';
import { problemMessage } from '../../core/api/problem-message';
import { State } from './workflow-draft';

type WorkflowFilters = { rules: string; requests: string; status: string };
type WorkflowReadInputs = {
  rulePage: Signal<number>;
  requestPage: Signal<number>;
  ruleSize: Signal<number>;
  requestSize: Signal<number>;
  filters: Signal<WorkflowFilters>;
  access: Signal<ReturnType<typeof workflowAccess>>;
  needsReviewers: Signal<boolean>;
};

/** Read-side state for one workflows screen. Effects are destroyed with its injection context. */
export class WorkflowReadStore {
  private readonly refresh = signal(0);
  private readonly loaded = signal<{
    org: string;
    ctx: string;
    tokens: AuthTokens;
    pages: string;
    data: State | null;
    error: string;
  } | null>(null);
  private readonly reviewerLoad = signal<{
    org: string;
    ctx: string;
    tokens: AuthTokens;
    items: readonly Reviewer[];
    error: string;
  } | null>(null);
  private readonly reviewerRevision = signal(0);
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
  readonly reviewerResult = computed(() => {
    const r = this.reviewerLoad();
    return r &&
      this.inputs.needsReviewers() &&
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
  constructor(
    private readonly session: SessionStore,
    private readonly api: WorkflowApi,
    private readonly inputs: WorkflowReadInputs,
  ) {
    effect((onCleanup) => {
      this.reviewerRevision();
      const needed = this.inputs.needsReviewers(),
        org = this.session.organizationId(),
        ctx = this.session.contextId(),
        tokens = this.session.tokens();
      this.reviewerLoad.set(null);
      if (
        !needed ||
        !org ||
        !ctx ||
        !tokens ||
        !this.inputs.access().admin ||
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
    effect((onCleanup) => {
      this.refresh();
      const org = this.session.organizationId(),
        ctx = this.session.contextId(),
        tokens = this.session.tokens(),
        pages = this.pages();
      const rp = this.inputs.rulePage(),
        sp = this.inputs.requestPage(),
        access = this.inputs.access(),
        filters = this.inputs.filters();
      if (!org || !ctx || !tokens || this.session.contextChanging() || !access.access) return;
      const set = (data: State | null, error: string) =>
        this.loaded.set({ org, ctx, tokens, pages, data, error });
      const sub = this.query(rp, sp, filters).subscribe({
        next: (data) => {
          const matches =
            matchesWorkflowPage(data.rules, org, ctx, rp) &&
            matchesWorkflowPage(data.requests, org, ctx, sp);
          set(matches ? data : null, matches ? '' : 'Respuesta de otro contexto.');
        },
        error: (e: unknown) => set(null, problemMessage(e)),
      });
      onCleanup(() => sub.unsubscribe());
    });
  }
  reload(): void {
    this.refresh.update((n) => n + 1);
  }

  pages(): string {
    return JSON.stringify([
      this.inputs.rulePage(),
      this.inputs.requestPage(),
      this.inputs.ruleSize(),
      this.inputs.requestSize(),
      this.inputs.filters(),
    ]);
  }

  query(rp: number, sp: number, filters: WorkflowFilters) {
    return forkJoin({
      rules: this.api.rules(rp, filters.rules, this.inputs.ruleSize()),
      requests: this.api.requests(sp, filters.requests, filters.status, this.inputs.requestSize()),
    });
  }

  acceptReviewedPage(
    org: string,
    ctx: string,
    tokens: AuthTokens,
    pages: string,
    data: State,
  ): void {
    if (
      this.session.tokens() === tokens &&
      !this.session.contextChanging() &&
      sameId(org, this.session.organizationId()) &&
      sameId(ctx, this.session.contextId()) &&
      this.pages() === pages
    )
      this.loaded.set({ org, ctx, tokens, pages, data, error: '' });
  }
}
