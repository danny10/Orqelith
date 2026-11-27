import { IconComponent } from '../../shared/ui/icon.component';
import { PaginationComponent } from '../../shared/ui/pagination.component';
import { readPageSize, validPageSize, writePageSize } from '../../shared/ui/page-preferences';
import { StatusPillComponent } from '../../shared/ui/status-pill.component';
import { workflowAccess } from '../../core/api/workflow.contracts';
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
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { AuthTokens } from '../../core/api/contracts';
import { BranchAssignmentApi } from '../../core/api/branch-assignment.api';
import {
  BranchAssignmentPage,
  BranchMember,
  canChangeAssignment,
  matchesBranchContext,
} from '../../core/api/branch-assignment.contracts';
import { problemMessage } from '../../core/api/problem-message';
import { SessionStore } from '../../core/auth/session.store';

type Context = { org: string; ctx: string; branch: string };
type State = { kind: 'ready'; data: BranchAssignmentPage } | { kind: 'error'; message: string };
type Draft = Context & { member: BranchMember; motivo: string };
@Component({
  selector: 'app-branch-assignments',
  standalone: true,
  imports: [
    IconComponent,
    PaginationComponent,
    StatusPillComponent,
    MatDialogModule,
    DraftDialogDirective,
    OperationNoticeComponent,
    RouterLink,
    FormsModule,
    MatButtonModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './branch-assignments.component.html',
  styleUrl: '../structure/structure.component.css',
})
export class BranchAssignmentsComponent {
  private readonly session = inject(SessionStore);
  readonly canManage = computed(() => workflowAccess(this.session.tokens()).admin);
  private readonly api = inject(BranchAssignmentApi);
  private readonly destroyRef = inject(DestroyRef);
  private readonly params = toSignal(inject(ActivatedRoute).paramMap);
  private readonly branch = computed(() => this.params()?.get('id') ?? '');
  private readonly refresh = signal(0);
  readonly page = signal(1);
  readonly pageSize = signal(readPageSize('branch-assignments'));
  resize(size: number): void {
    if (!validPageSize(size) || this.saving() || this.activeDraft()) return;
    writePageSize('branch-assignments', size);
    this.page.set(1);
    this.pageSize.set(size);
  }
  goPage(page: number): void {
    if (page >= 1 && page <= 10000 && !this.saving() && !this.activeDraft()) this.page.set(page);
  }
  dismiss(): void {
    this.draft.set(null);
  }
  readonly saving = signal(false);
  private readonly response = signal<
    (Context & { tokens: AuthTokens; page: number; size: number; state: State }) | null
  >(null);
  private readonly draft = signal<Draft | null>(null);
  private readonly message = signal<(Context & { text: string; error: boolean }) | null>(null);
  private current(c: Context): boolean {
    return (
      this.canManage() &&
      !this.session.contextChanging() &&
      c.org === this.session.organizationId() &&
      c.ctx === this.session.contextId() &&
      c.branch === this.branch()
    );
  }
  readonly state = computed(() => {
    const r = this.response();
    return r &&
      this.current(r) &&
      r.tokens === this.session.tokens() &&
      r.page === this.page() &&
      r.size === this.pageSize()
      ? r.state
      : null;
  });
  readonly activeDraft = computed(() => {
    const d = this.draft();
    return d && this.current(d) ? d : null;
  });
  readonly activeMessage = computed(() => {
    const m = this.message();
    return m && this.current(m) ? m : null;
  });
  readonly canChange = canChangeAssignment;
  constructor() {
    effect(() => {
      const d = this.draft();
      if (d && !this.activeDraft()) this.draft.set(null);
    });
    foregroundRefreshEvents()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        if (!this.saving() && !this.activeDraft()) this.refresh.update((n) => n + 1);
      });

    effect((onCleanup) => {
      this.refresh();
      const org = this.session.organizationId(),
        ctx = this.session.contextId(),
        tokens = this.session.tokens(),
        branch = this.branch(),
        page = this.page(),
        size = this.pageSize();
      if (!org || !ctx || !tokens || !branch || !this.canManage() || this.session.contextChanging())
        return;
      const set = (state: State) =>
        this.response.set({ org, ctx, branch, tokens, page, size, state });
      const subscription = this.api.list(branch, page, size).subscribe({
        next: (data) =>
          set(
            matchesBranchContext(data, org, ctx, branch, page)
              ? { kind: 'ready', data }
              : { kind: 'error', message: 'La respuesta no coincide con el contexto actual.' },
          ),
        error: (err: unknown) => set({ kind: 'error', message: problemMessage(err) }),
      });
      onCleanup(() => subscription.unsubscribe());
    });
  }
  reload(): void {
    this.response.set(null);
    this.refresh.update((x) => x + 1);
  }
  turn(delta: number): void {
    if (!this.saving() && !this.activeDraft())
      this.page.update((n) => Math.max(1, Math.min(10000, n + delta)));
  }
  begin(member: BranchMember): void {
    const state = this.state(),
      org = this.session.organizationId(),
      ctx = this.session.contextId(),
      branch = this.branch();
    if (
      !org ||
      !ctx ||
      !this.canManage() ||
      state?.kind !== 'ready' ||
      this.saving() ||
      !canChangeAssignment(member, state.data.sucursalActiva)
    )
      return;
    this.message.set(null);
    this.draft.set({ org, ctx, branch, member, motivo: '' });
  }
  edit(value: string): void {
    if (!this.saving()) this.draft.update((d) => (d ? { ...d, motivo: value } : null));
  }
  cancel(): void {
    if (!this.saving()) this.draft.set(null);
  }
  valid(d: Draft): boolean {
    return (
      d.motivo.trim().length >= 5 &&
      d.motivo.trim().length <= 500 &&
      ![...d.motivo].some((c) => {
        const n = c.charCodeAt(0);
        return n < 32 || (n >= 127 && n <= 159);
      })
    );
  }
  save(): void {
    const d = this.activeDraft();
    if (!d || this.saving() || !this.valid(d)) return;
    const state = this.state();
    if (
      state?.kind !== 'ready' ||
      !state.data.miembros.some(
        (m) =>
          m.usuarioId === d.member.usuarioId &&
          m.version === d.member.version &&
          m.asignada === d.member.asignada &&
          canChangeAssignment(m, state.data.sucursalActiva),
      )
    )
      return;
    this.saving.set(true);
    this.message.set(null);
    const finish = (text: string, error: boolean) => {
      this.saving.set(false);
      this.draft.set(null);
      if (this.current(d)) {
        this.message.set({ ...d, text, error });
        this.reload();
      }
    };
    this.api
      .update(d.branch, d.member.usuarioId, {
        organizacionId: d.org,
        contextoId: d.ctx,
        version: d.member.version,
        activa: !d.member.asignada,
        motivo: d.motivo.trim(),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => finish('Asignación actualizada.', false),
        error: (err: unknown) => finish(problemMessage(err), true),
      });
  }
}
