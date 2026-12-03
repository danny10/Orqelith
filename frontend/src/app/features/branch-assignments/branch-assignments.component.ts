import { Roles } from '../../core/auth/roles';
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
import { EMPTY, finalize, map, switchMap } from 'rxjs';
import { ConflictNoticeComponent } from '../../shared/ui/conflict-notice.component';
import { stateIntentPlan } from '../../shared/ui/state-intent-review';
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
import { isWriteConflict, WriteConflict } from '../../shared/ui/write-conflict';
import { SessionStore } from '../../core/auth/session.store';

type Context = { org: string; ctx: string; branch: string };
type State = { kind: 'ready'; data: BranchAssignmentPage } | { kind: 'error'; message: string };
type Draft = Context & { ownerKey: string; member: BranchMember; motivo: string };
@Component({
  providers: [WriteConflict],
  selector: 'app-branch-assignments',
  standalone: true,
  imports: [
    IconComponent,
    PaginationComponent,
    StatusPillComponent,
    MatDialogModule,
    DraftDialogDirective,
    OperationNoticeComponent,
    ConflictNoticeComponent,
    RouterLink,
    FormsModule,
    MatButtonModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './branch-assignments.component.html',
  styleUrl: '../structure/structure.component.css',
})
export class BranchAssignmentsComponent {
  readonly roleIds = Roles;
  readonly writeConflict = inject(WriteConflict);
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
    this.writeConflict.reset();
    this.draft.set(null);
    this.refresh.update((n) => n + 1);
  }
  readonly saving = signal(false);
  readonly reviewing = signal(false);
  readonly reviewError = signal('');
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
    return d && this.current(d) && this.writeConflict.isCurrent(d.ownerKey) ? d : null;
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
    const ownerKey = this.writeConflict.contextKey();
    if (
      !ownerKey ||
      !org ||
      !ctx ||
      !this.canManage() ||
      state?.kind !== 'ready' ||
      this.saving() ||
      this.activeDraft() ||
      !canChangeAssignment(member, state.data.sucursalActiva)
    )
      return;
    this.writeConflict.reset();
    this.message.set(null);
    this.reviewError.set('');
    this.draft.set({ org, ctx, branch, ownerKey, member, motivo: '' });
  }
  edit(value: string): void {
    if (!this.saving() && !this.reviewing())
      this.draft.update((d) => (d ? { ...d, motivo: value } : null));
  }
  cancel(): void {
    if (!this.saving() && !this.reviewing()) this.dismiss();
  }
  valid(d: Draft): boolean {
    return (
      !this.writeConflict.blocked() &&
      !this.reviewing() &&
      d.motivo.trim().length >= 5 &&
      d.motivo.trim().length <= 500 &&
      ![...d.motivo].some((c) => {
        const n = c.charCodeAt(0);
        return n < 32 || (n >= 127 && n <= 159);
      })
    );
  }
  reviewDifferences(): void {
    const d = this.activeDraft();
    if (!d || !this.writeConflict.blocked() || this.saving() || this.reviewing()) return;
    const page = this.page(),
      size = this.pageSize();
    const stillCurrent = () =>
      this.activeDraft() === d &&
      this.writeConflict.blocked() &&
      this.page() === page &&
      this.pageSize() === size;
    this.reviewError.set('');
    this.reviewing.set(true);
    this.api
      .list(d.branch, page, size)
      .pipe(
        switchMap((data) => {
          if (!stillCurrent()) return EMPTY;
          const member = data.miembros.find((entry) => entry.usuarioId === d.member.usuarioId);
          if (!matchesBranchContext(data, d.org, d.ctx, d.branch, page) || !member) {
            this.draft.set(null);
            this.writeConflict.inform(
              'No se puede continuar',
              'No se pudo recuperar la misma asignación autorizada.',
              false,
              () => this.reload(),
            );
            return EMPTY;
          }
          const plan = stateIntentPlan(
            `Asignación: ${member.nombre} (${member.rol})`,
            d.member.asignada,
            member.asignada,
            'Asignada',
            'Sin asignar',
          );
          if (!plan) {
            this.draft.set(null);
            this.writeConflict.inform(
              'Operación ya realizada',
              'La asignación ya tiene el estado solicitado. No se enviará otra operación.',
              true,
              () => this.reload(),
            );
            return EMPTY;
          }
          if (
            !canChangeAssignment(member, data.sucursalActiva) ||
            (member.asignada && !member.version)
          ) {
            this.draft.set(null);
            this.writeConflict.inform(
              'No se puede continuar',
              'La asignación ya no permite esta operación.',
              false,
              () => this.reload(),
            );
            return EMPTY;
          }
          return this.writeConflict.review(plan).pipe(map((values) => ({ data, member, values })));
        }),
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          this.reviewing.set(false);
          this.writeConflict.resumeEditor();
        }),
      )
      .subscribe({
        next: ({ data, member, values }) => {
          if (!stillCurrent()) return;
          if (!values) {
            this.dismiss();
            return;
          }
          const tokens = this.session.tokens();
          if (!tokens) return;
          if (values.get('state')?.[0] !== (d.member.asignada ? 'Sin asignar' : 'Asignada')) {
            this.dismiss();
            return;
          }
          this.response.set({
            org: d.org,
            ctx: d.ctx,
            branch: d.branch,
            tokens,
            page,
            size,
            state: { kind: 'ready', data },
          });
          this.draft.set({ ...d, member });
          this.writeConflict.reset();
        },
        error: (err: unknown) => {
          if (stillCurrent()) {
            this.reviewing.set(false);
            this.writeConflict.reject(
              problemMessage(err),
              true,
              () => this.reviewDifferences(),
              () => this.dismiss(),
            );
          }
        },
      });
  }
  save(): void {
    const d = this.activeDraft();
    if (!d || this.saving() || !this.valid(d)) return;
    const state = this.state();
    if (state?.kind !== 'ready') return;
    if (
      !state.data.miembros.some(
        (m) =>
          m.usuarioId === d.member.usuarioId &&
          m.version === d.member.version &&
          m.asignada === d.member.asignada &&
          canChangeAssignment(m, state.data.sucursalActiva),
      )
    ) {
      this.writeConflict.prepare(() => this.reviewDifferences());
      return;
    }
    this.saving.set(true);
    this.message.set(null);
    const finish = (text: string, error: boolean) => {
      this.saving.set(false);
      if (this.current(d) && this.writeConflict.isCurrent(d.ownerKey)) {
        this.draft.set(null);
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
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.saving.set(false)),
      )
      .subscribe({
        next: () => finish('Asignación actualizada.', false),
        error: (err: unknown) => {
          if (
            this.current(d) &&
            this.writeConflict.isCurrent(d.ownerKey) &&
            isWriteConflict(err) &&
            !!this.activeDraft()
          ) {
            this.saving.set(false);
            this.writeConflict.prepare(() => this.reviewDifferences());
          } else finish(problemMessage(err), true);
        },
      });
  }
}
