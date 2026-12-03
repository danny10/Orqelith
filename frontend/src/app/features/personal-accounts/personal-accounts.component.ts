import { Roles } from '../../core/auth/roles';
import { IconComponent } from '../../shared/ui/icon.component';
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
  DestroyRef,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { SessionStore } from '../../core/auth/session.store';
import { PersonalAccount, PersonalAccountsApi } from '../../core/api/personal-accounts.api';
import { Paged } from '../../core/api/contracts';
import {
  normalizeProvision,
  ProvisionDraft,
} from '../../core/api/organization-management.contracts';
import { problemMessage } from '../../core/api/problem-message';
import { isWriteConflict, WriteConflict } from '../../shared/ui/write-conflict';
import { ProvisionFieldsComponent } from '../organizations/provision-fields.component';
import { newProvision, validProvision } from '../organizations/provision-draft';
import { EMPTY, finalize, map, switchMap } from 'rxjs';
import { ConflictNoticeComponent } from '../../shared/ui/conflict-notice.component';
import { stateIntentPlan } from '../../shared/ui/state-intent-review';

type View = {
  key: string;
  page: number;
  size: number;
  query: string;
  data: Paged<PersonalAccount> | null;
  error: string;
};
type Draft =
  | { key: string; usuario: ProvisionDraft; account?: never; motivo: string }
  | { key: string; account: PersonalAccount; usuario?: never; motivo: string };
@Component({
  providers: [WriteConflict],
  selector: 'app-personal-accounts',
  standalone: true,
  imports: [
    IconComponent,
    PaginationComponent,
    StatusPillComponent,
    MatDialogModule,
    DraftDialogDirective,
    OperationNoticeComponent,
    ConflictNoticeComponent,
    FormsModule,
    MatButtonModule,
    ProvisionFieldsComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './personal-accounts.component.html',
  styleUrl: './personal-accounts.component.css',
})
export class PersonalAccountsComponent {
  readonly writeConflict = inject(WriteConflict);
  private readonly api = inject(PersonalAccountsApi);
  private readonly session = inject(SessionStore);
  private readonly destroy = inject(DestroyRef);
  readonly key = computed(() => {
    const t = this.session.tokens();
    return t &&
      !this.session.organizationId() &&
      !this.session.contextChanging() &&
      !this.session.passwordChangeRequired() &&
      this.session.roles().includes(Roles.globalAdmin)
      ? `${t.userId}:${this.session.sessionId}:${this.session.contextId()}`
      : '';
  });
  private readonly view = signal<View | null>(null);
  private readonly draft = signal<Draft | null>(null);
  private readonly notice = signal<{ key: string; text: string; error: boolean } | null>(null);
  private readonly revision = signal(0);
  readonly page = signal(1);
  readonly pageSize = signal(readPageSize('personal-accounts'));
  resize(size: number) {
    if (!validPageSize(size) || this.saving() || this.currentDraft()) return;
    writePageSize('personal-accounts', size);
    this.page.set(1);
    this.pageSize.set(size);
  }
  goPage(page: number) {
    if (page >= 1 && !this.saving() && !this.currentDraft()) this.page.set(page);
  }
  resetSearch() {
    this.searchText = '';
    this.search();
  }
  dismiss() {
    this.writeConflict.reset();
    this.draft.set(null);
    this.revision.update((n) => n + 1);
  }
  readonly query = signal('');
  searchText = '';
  readonly saving = signal(false);
  readonly reviewing = signal(false);
  readonly reviewError = signal('');
  readonly showErrors = signal(false);
  readonly result = computed(() => {
    const v = this.view();
    return v &&
      v.key === this.key() &&
      v.page === this.page() &&
      v.size === this.pageSize() &&
      v.query === this.query()
      ? v
      : null;
  });
  readonly currentDraft = computed(() => {
    const d = this.draft();
    return d && d.key === this.key() ? d : null;
  });
  readonly message = computed(() => {
    const n = this.notice();
    return n && n.key === this.key() ? n : null;
  });
  constructor() {
    foregroundRefreshEvents()
      .pipe(takeUntilDestroyed(this.destroy))
      .subscribe(() => {
        if (!this.saving() && !this.currentDraft()) this.revision.update((n) => n + 1);
      });

    effect((onCleanup) => {
      this.revision();
      const key = this.key(),
        page = this.page(),
        size = this.pageSize(),
        query = this.query();
      if (!key) return;
      const sub = this.api.list(page, query, size).subscribe({
        next: (data) => this.view.set({ key, page, size, query, data, error: '' }),
        error: (err: unknown) =>
          this.view.set({ key, page, size, query, data: null, error: problemMessage(err) }),
      });
      onCleanup(() => sub.unsubscribe());
    });
    // Clear secrets and draft on context loss, even if a cached route remains mounted.
    effect(() => {
      const key = this.key(),
        d = this.draft();
      if (d && d.key !== key) this.draft.set(null);
    });
  }
  previousPage() {
    if (this.page() > 1) this.page.update((n) => n - 1);
  }
  nextPage() {
    this.page.update((n) => n + 1);
  }
  reload() {
    this.revision.update((n) => n + 1);
  }
  search() {
    if (this.saving()) return;
    this.page.set(1);
    this.query.set(this.searchText.trim());
    this.reload();
  }
  begin(account?: PersonalAccount) {
    const key = this.key();
    if (!key || this.saving() || this.currentDraft()) return;
    this.writeConflict.reset();
    this.notice.set(null);
    this.showErrors.set(false);
    this.reviewError.set('');
    this.draft.set(
      account ? { key, account, motivo: '' } : { key, usuario: newProvision(), motivo: '' },
    );
  }
  editReason(motivo: string) {
    if (!this.saving() && !this.reviewing())
      this.draft.update((d) => (d ? { ...d, motivo } : null));
  }
  cancel() {
    if (!this.saving() && !this.reviewing()) this.dismiss();
  }
  reviewDifferences(): void {
    const d = this.currentDraft();
    if (!d?.account || !this.writeConflict.blocked() || this.saving() || this.reviewing()) return;
    const original = d.account;
    const page = this.page(),
      size = this.pageSize(),
      query = this.query();
    const stillCurrent = () =>
      this.currentDraft() === d &&
      this.writeConflict.blocked() &&
      this.page() === page &&
      this.pageSize() === size &&
      this.query() === query;
    this.reviewError.set('');
    this.reviewing.set(true);
    this.api
      .list(page, query, size)
      .pipe(
        switchMap((data) => {
          if (!stillCurrent()) return EMPTY;
          const account = data.registros.find((entry) => entry.usuarioId === original.usuarioId);
          if (data.pagina !== page || !account?.version) {
            this.draft.set(null);
            this.writeConflict.inform(
              'No se puede continuar',
              'No se pudo recuperar la misma cuenta autorizada.',
              false,
              () => this.reload(),
            );
            return EMPTY;
          }
          const plan = stateIntentPlan(
            `Estado: ${account.nombreCompleto}`,
            original.activo,
            account.activo,
            'Activa',
            'Inactiva',
          );
          if (!plan) {
            this.draft.set(null);
            this.writeConflict.inform(
              'Operación ya realizada',
              'La cuenta ya tiene el estado solicitado. No se enviará otra operación.',
              true,
              () => this.reload(),
            );
            return EMPTY;
          }
          return this.writeConflict.review(plan).pipe(map((values) => ({ data, account, values })));
        }),
        takeUntilDestroyed(this.destroy),
        finalize(() => {
          this.reviewing.set(false);
          this.writeConflict.resumeEditor();
        }),
      )
      .subscribe({
        next: ({ data, account, values }) => {
          if (!stillCurrent()) return;
          if (!values) {
            this.dismiss();
            return;
          }
          if (values.get('state')?.[0] !== (original.activo ? 'Inactiva' : 'Activa')) {
            this.dismiss();
            return;
          }
          this.view.set({ key: d.key, page, size, query, data, error: '' });
          this.draft.set({ key: d.key, account, motivo: d.motivo });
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
  save() {
    const d = this.currentDraft();
    if (!d || this.saving() || this.reviewing() || this.writeConflict.blocked()) return;
    this.showErrors.set(true);
    const reason = d.motivo.trim();
    if (reason.length < 5 || reason.length > 500) return;
    if (
      d.usuario &&
      (!validProvision(d.usuario) || d.usuario.vincularExistente || d.usuario.enviarInvitacion)
    )
      return;
    if (d.account && !d.account.version) return;
    const key = d.key;
    const request = d.usuario
      ? this.api.create(normalizeProvision(d.usuario), reason)
      : this.api.state(d.account.usuarioId, !d.account.activo, d.account.version!, reason);
    // Provisioning secrets are discarded immediately. State-change drafts contain only the reason.
    if (d.usuario) this.draft.set(null);
    this.saving.set(true);
    this.notice.set(null);
    request
      .pipe(
        takeUntilDestroyed(this.destroy),
        finalize(() => this.saving.set(false)),
      )
      .subscribe({
        next: () => {
          if (this.key() === key) {
            this.draft.set(null);
            this.notice.set({ key, text: 'Cuenta actualizada.', error: false });
            this.reload();
          }
        },
        error: (err: unknown) => {
          if (this.key() === key) {
            if (d.account && isWriteConflict(err) && this.currentDraft()) {
              this.saving.set(false);
              this.writeConflict.prepare(() => this.reviewDifferences());
              return;
            }
            if (
              this.writeConflict.report(
                err,
                !!this.currentDraft(),
                undefined,
                d.account ? () => this.reviewDifferences() : undefined,
              )
            ) {
              if (!d.account) this.reload();
              return;
            }
            this.draft.set(null);
            this.notice.set({ key, text: problemMessage(err), error: true });
            this.reload();
          }
        },
      });
  }
}
