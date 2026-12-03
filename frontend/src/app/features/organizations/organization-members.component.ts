import { buildMemberBatchCommand, executeMemberBatch } from './member-batch-command';
import { loadEditableMemberAccount } from './member-account-query';
import { describeMemberAccess } from './member-access-presentation';
import { MemberListStore } from './member-list.store';
import { allRowsSelected, toggleRow } from '../../shared/ui/row-selection';
import {
  prepareMemberReview,
  resolveMemberReview,
  OperationResult,
  RejectedOperation,
} from './member-operation-review';
import { Roles } from '../../core/auth/roles';
import { RowSelectionDirective } from '../../shared/directives/row-selection.directive';
import { foregroundRefreshEvents } from '../../shared/ui/foreground-refresh';
import { MatDialog, MatDialogRef } from '@angular/material/dialog';
import { CatalogSelectComponent } from '../../shared/ui/catalog-select.component';
import { PermissionPickerComponent } from '../../shared/ui/permission-picker.component';
import {
  BatchMode,
  MemberMode,
  MemberDialogData,
  MemberDialogResult,
  MemberOperationDialogComponent,
} from './member-operation-dialog.component';
import { membershipsOf, memberRoleName, memberRoleOptions } from './member-selection';
import { batchResultMessage } from './member-batch-result';
import { NotificationService } from '../../shared/ui/notification.service';
import { IconComponent } from '../../shared/ui/icon.component';
import { StatusPillComponent } from '../../shared/ui/status-pill.component';
import { SkeletonComponent } from '../../shared/ui/skeleton.component';
import { PaginationComponent } from '../../shared/ui/pagination.component';
import { SortHeaderComponent } from '../../shared/ui/sort-header.component';
import { OrganizationSelectComponent } from '../../shared/ui/organization-select.component';
import { validPageSize } from '../../shared/ui/page-preferences';
import {
  ChangeDetectionStrategy,
  ChangeDetectorRef,
  Component,
  DestroyRef,
  Injector,
  afterNextRender,
  inject,
  signal,
  computed,
  effect,
  untracked,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink, Router } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatMenuModule } from '@angular/material/menu';
import { finalize, switchMap, EMPTY, Observable, map } from 'rxjs';
import {
  ManagedMember,
  OPERATOR_PERMISSIONS,
  UserBatchResult,
} from '../../core/api/organization-management.contracts';
import { OrganizationManagementApi } from '../../core/api/organization-management.api';
import { SessionStore } from '../../core/auth/session.store';
import { problemMessage } from '../../core/api/problem-message';
import { isWriteConflict, WriteConflict } from '../../shared/ui/write-conflict';
import { ConflictNoticeComponent } from '../../shared/ui/conflict-notice.component';
import { accountFields, accountReviewPlan, reviewedAccount } from './member-conflict';
import { ProvisionFieldsComponent } from './provision-fields.component';
import { newProvision, validProvision } from './provision-draft';
import { PersonalFieldsComponent } from '../../shared/ui/personal-fields.component';
import { newPersonal, validPersonal } from '../../core/api/personal-data';
@Component({
  providers: [WriteConflict, MemberListStore],
  selector: 'app-organization-members',
  standalone: true,
  imports: [
    RowSelectionDirective,
    CatalogSelectComponent,
    ConflictNoticeComponent,
    PermissionPickerComponent,
    FormsModule,
    RouterLink,
    MatButtonModule,
    MatMenuModule,
    ProvisionFieldsComponent,
    PersonalFieldsComponent,
    SkeletonComponent,
    PaginationComponent,
    IconComponent,
    StatusPillComponent,
    SortHeaderComponent,
    OrganizationSelectComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './organization-members.component.html',
  styleUrls: ['../../shared/ui/management-list.css', './organization-members.component.css'],
})
export class OrganizationMembersComponent {
  readonly roleIds = Roles;
  readonly writeConflict = inject(WriteConflict);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly dialog = inject(MatDialog);
  private readonly injector = inject(Injector);
  private readonly notifications = inject(NotificationService);
  private readonly api = inject(OrganizationManagementApi);
  private readonly destroy = inject(DestroyRef);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  readonly session = inject(SessionStore);
  readonly isGlobal = computed(() => this.session.roles().includes(Roles.globalAdmin));
  readonly id = this.route.snapshot.paramMap.get('id') ?? '';
  private readonly list = inject(MemberListStore);
  readonly data = this.list.data;
  readonly error = this.list.error;
  readonly notice = signal(
    this.router.currentNavigation()?.extras.state?.['invitationFailed']
      ? 'Organización creada. No se entregó el correo; puedes reenviar la invitación.'
      : '',
  );
  readonly pending = signal(false);
  private readonly rejectedOperation = signal<RejectedOperation | null>(null);
  readonly operationDraft = computed(() => {
    const d = this.rejectedOperation();
    return d && this.writeConflict.isCurrent(d.key) ? d : null;
  });
  readonly reviewing = signal(false);
  readonly operationDialogOpen = signal(false);
  readonly reviewError = signal('');
  readonly loading = this.list.loading;
  readonly mode = signal<
    | 'none'
    | 'create'
    | 'edit'
    | 'account'
    | 'assign'
    | 'disable'
    | 'enable'
    | 'accountDisable'
    | 'accountEnable'
    | 'manage'
  >('none');
  readonly selected = signal<ManagedMember | null>(null);
  readonly selection = this.list.selection;
  readonly allowed = OPERATOR_PERMISSIONS;
  readonly membershipsOf = membershipsOf;
  readonly roleOptions = computed(() => memberRoleOptions(this.isGlobal()));
  readonly filterRoles = [
    { value: Roles.companyAdmin, label: 'Administrador Empresa' },
    { value: Roles.operator, label: 'Operador' },
    { value: Roles.consultation, label: 'Consulta' },
  ];
  readonly states = [
    { value: 'true', label: 'Activa' },
    { value: 'false', label: 'Inactiva' },
  ];
  query = '';
  filterRole = '';
  state = '';
  accountStateFilter = '';
  filterOrg = '';
  role: string = Roles.operator;
  permissions: string[] = [];
  user = newProvision();
  target = '';
  personal = newPersonal();
  readonly validPersonal = validPersonal;
  sort = 'nombre';
  direction: 'asc' | 'desc' = 'asc';
  get pageSize(): number {
    return this.list.pageSize;
  }
  private memberDialog: MatDialogRef<
    MemberOperationDialogComponent,
    MemberDialogResult | null
  > | null = null;
  constructor() {
    let previous = this.writeConflict.contextKey();
    effect(() => {
      const current = this.writeConflict.contextKey();
      if (current === previous) return;
      previous = current;
      untracked(() => {
        this.memberDialog?.close(null);
        this.rejectedOperation.set(null);
        this.reviewError.set('');
        this.writeConflict.reset();
        this.user.password = null;
        this.user.confirmarPassword = null;
        this.user = newProvision();
        this.mode.set('none');
        this.selected.set(null);
        this.selection.set([]);
        this.personal = newPersonal();
        this.data.set(null);
        this.error.set('');
        if (current !== null) this.searchMembers();
        else this.list.refresh();
      });
    });
    this.destroy.onDestroy(() => {
      this.memberDialog?.close(null);
      this.user.password = null;
      this.user.confirmarPassword = null;
    });
    this.searchMembers();
    foregroundRefreshEvents()
      .pipe(takeUntilDestroyed(this.destroy))
      .subscribe(() => {
        if (
          !this.pending() &&
          !this.loading() &&
          this.mode() === 'none' &&
          !this.selection().length &&
          document.visibilityState === 'visible'
        )
          this.list.refresh();
      });
  }
  cancelEditor(refresh = true): void {
    if (this.pending() || this.reviewing() || this.memberDialog) return;

    this.rejectedOperation.set(null);
    this.reviewError.set('');
    this.user.password = null;
    this.user.confirmarPassword = null;
    this.writeConflict.reset();
    this.mode.set('none');
    this.selection.set([]);
    if (refresh) this.list.refresh();
  }
  provisionChanged(): void {
    this.cdr.markForCheck();
  }
  resize(size: number): void {
    if (!validPageSize(size) || this.mode() !== 'none') return;
    this.list.resize(size);
  }
  page(p: number): void {
    this.list.page(p);
  }
  searchMembers(): void {
    if (this.mode() !== 'none') return;
    this.list.search({
      agruparUsuarios: this.isGlobal() && !this.id && !this.filterOrg,
      organizacionId: this.id || this.filterOrg || undefined,
      busqueda: this.query.trim(),
      rol: this.filterRole,
      activa: this.state === '' ? undefined : this.state === 'true',
      usuarioActivo:
        this.accountStateFilter === '' ? undefined : this.accountStateFilter === 'true',
      ordenCampo: this.sort,
      ordenDireccion: this.direction,
    });
  }
  reset(): void {
    this.query = this.filterRole = this.state = this.accountStateFilter = this.filterOrg = '';
    this.sort = 'nombre';
    this.direction = 'asc';
    this.searchMembers();
  }
  sortBy(field: string): void {
    if (this.mode() !== 'none' || this.pending()) return;
    this.direction = this.sort === field && this.direction === 'asc' ? 'desc' : 'asc';
    this.sort = field;
    this.searchMembers();
  }
  canManage(m: ManagedMember): boolean {
    return (
      m.usuarioId !== this.session.tokens()?.userId && (this.isGlobal() || m.rol === Roles.operator)
    );
  }
  key(m: ManagedMember): string {
    return this.list.key(m);
  }
  origin(m: ManagedMember): ManagedMember {
    return membershipsOf(m).find((x) => x.organizacionId === m.organizacionOrigenId) ?? m;
  }
  readonly roleName = memberRoleName;
  roleLabel(m: ManagedMember): string {
    return new Set(membershipsOf(m).map((x) => x.rol)).size > 1
      ? 'Varios roles'
      : this.roleName(m.rol);
  }
  private scrollEditor(): void {
    afterNextRender(
      () => {
        document
          .getElementById('member-editor')
          ?.scrollIntoView({ behavior: 'smooth', block: 'start' });
        document.getElementById('member-editor-title')?.focus({ preventScroll: true });
      },
      { injector: this.injector },
    );
  }
  changeRole(role: string): void {
    if (this.role !== role) {
      this.role = role;
      this.permissions = [];
    }
  }
  checked(m: ManagedMember): boolean {
    return this.list.selectionKeys().has(this.key(m));
  }
  toggleSelected(m: ManagedMember): void {
    if (!this.canManage(m) || this.pending()) return;
    this.selection.update((old) => toggleRow<ManagedMember>(old, m, (x) => this.key(x)));
  }
  allSelected(): boolean {
    const rows = this.data()?.registros.filter((m) => this.canManage(m)) ?? [];
    return allRowsSelected<ManagedMember>(rows, (m) => this.checked(m));
  }
  toggleAll(): void {
    if (this.mode() !== 'none' || this.pending() || this.loading()) return;
    this.selection.set(
      this.allSelected() ? [] : (this.data()?.registros.filter((m) => this.canManage(m)) ?? []),
    );
  }
  newMember(): void {
    if (this.pending() || this.mode() !== 'none') return;
    this.writeConflict.reset();
    this.user = newProvision();
    this.role = Roles.operator;
    this.permissions = [];
    this.target = this.id || (!this.isGlobal() ? (this.session.organizationId() ?? '') : '');
    this.mode.set('create');
    this.notice.set('');
    this.error.set('');
    this.scrollEditor();
  }
  edit(m: ManagedMember): void {
    if (!this.canManage(m)) return;
    this.openOperation('edit', [m]);
  }
  manage(m: ManagedMember): void {
    if (!this.canManage(m)) return;
    this.openOperation('manage', [m]);
  }
  editAccount(m: ManagedMember): void {
    const key = this.writeConflict.contextKey();
    if (!key || !this.canManage(m) || !m.version || this.pending() || this.mode() !== 'none')
      return;
    this.writeConflict.reset();
    this.pending.set(true);
    this.error.set('');
    loadEditableMemberAccount(this.api, m, (row) => this.canManage(row))
      .pipe(
        takeUntilDestroyed(this.destroy),
        finalize(() => this.pending.set(false)),
      )
      .subscribe({
        next: (latest) => {
          if (!this.writeConflict.isCurrent(key) || this.mode() !== 'none') return;
          if (!latest) {
            this.notifications.error(
              'No se pudo abrir la cuenta',
              'No se recuperó la misma cuenta autorizada. Actualiza el listado.',
            );
            return;
          }
          this.selected.set(latest);
          this.personal = accountFields(latest);
          this.reviewError.set('');
          this.mode.set('account');
          this.scrollEditor();
        },
        error: (err: unknown) => {
          if (this.writeConflict.isCurrent(key))
            this.notifications.error('No se pudo abrir la cuenta', problemMessage(err));
        },
      });
  }
  accountProfileIncomplete(): boolean {
    const member = this.selected();
    return !!member && !validPersonal(accountFields(member));
  }
  activeCount(m: ManagedMember): number {
    return membershipsOf(m).filter((x) => x.activa && x.organizacionActiva !== false).length;
  }
  valid(): boolean {
    return (
      this.roleOptions().some((r) => r.value === this.role) &&
      !this.user.vincularExistente &&
      validProvision(this.user) &&
      !!this.target
    );
  }
  resend(m: ManagedMember): void {
    if (this.pending() || !this.canManage(m)) return;
    this.pending.set(true);
    this.api
      .resendInvite(m.organizacionId, m.usuarioId)
      .pipe(
        takeUntilDestroyed(this.destroy),
        finalize(() => this.pending.set(false)),
      )
      .subscribe({
        next: (r) => {
          if (r.invitacionEnviada) this.notifications.success('Invitación enviada');
          else
            this.notifications.warning(
              'Invitación no entregada',
              'No fue posible entregar el correo.',
            );
        },
        error: (err) => this.error.set(problemMessage(err)),
      });
  }
  private performOperation<T>(
    request: Observable<T>,
    success: (result: T) => void,
    onConflict?: (err: unknown) => void,
  ): void {
    const key = this.writeConflict.contextKey();
    if (key === null) return;
    this.pending.set(true);
    this.error.set('');
    request
      .pipe(
        takeUntilDestroyed(this.destroy),
        finalize(() => this.pending.set(false)),
      )
      .subscribe({
        next: (result) => {
          if (!this.writeConflict.isCurrent(key)) return;
          this.rejectedOperation.set(null);
          this.writeConflict.reset();
          this.mode.set('none');
          success(result);
          this.page(this.list.pageNumber);
        },
        error: (err: unknown) => {
          if (!this.writeConflict.isCurrent(key)) return;
          if (isWriteConflict(err)) {
            if (onConflict) onConflict(err);
            else {
              this.writeConflict.report(
                err,
                this.mode() === 'account',
                undefined,
                this.mode() === 'account' ? () => this.reviewAccount() : undefined,
              );
              if (this.mode() !== 'account') this.page(this.list.pageNumber);
            }
            return;
          }
          if (this.operationDraft()) {
            this.pending.set(false);
            this.cancelEditor();
            this.writeConflict.inform(
              'No se pudo completar la operación',
              problemMessage(err),
              false,
            );
            return;
          }
          if (this.mode() === 'account') this.error.set(problemMessage(err));
          else {
            this.mode.set('none');
            this.notifications.error('No se pudo completar la operación', problemMessage(err));
          }
        },
      });
  }
  private perform(
    request: Observable<unknown>,
    message: string,
    onConflict?: (err: unknown) => void,
  ): void {
    this.performOperation(request, () => this.notifications.success(message), onConflict);
  }
  private performBatch(
    request: Observable<UserBatchResult>,
    mode: BatchMode,
    localOmitted: number,
    onConflict: (err: unknown) => void,
  ): void {
    this.performOperation<UserBatchResult>(
      request,
      (result) => {
        if (!result) {
          this.notifications.warning(
            'Resultado sin resumen',
            'El servidor no devolvió las cantidades. Actualiza el listado y verifica que las APIs tengan la misma versión.',
          );
          return;
        }
        const description = batchResultMessage(result, mode, localOmitted);
        this.notifications.success(
          result.procesados === 0 ? 'Sin cambios de estado' : 'Operación completada',
          description,
        );
      },
      onConflict,
    );
  }
  beginBatch(mode: BatchMode): void {
    if (!this.selection().length || this.pending() || this.mode() !== 'none') return;
    this.openOperation(mode, this.selection());
  }
  private openOperation(mode: MemberMode, rows: ManagedMember[], initial?: OperationResult): void {
    const key = this.writeConflict.contextKey();
    if (
      key === null ||
      this.pending() ||
      this.memberDialog ||
      this.reviewing() ||
      (!!this.operationDraft() && !initial) ||
      (!initial && this.mode() !== 'none') ||
      !rows.length ||
      rows.some((m) => !this.canManage(m))
    )
      return;
    this.writeConflict.reset();
    this.mode.set(mode);
    this.error.set('');
    this.notice.set('');
    const ref = this.dialog.open<
      MemberOperationDialogComponent,
      MemberDialogData,
      MemberDialogResult | null
    >(MemberOperationDialogComponent, {
      data: { mode, rows, global: this.isGlobal(), initial },
      width: '680px',
      maxWidth: 'calc(100vw - 24px)',
      panelClass: 'orq-confirm-dialog',
      autoFocus: 'dialog',
    });
    this.memberDialog = ref;
    this.operationDialogOpen.set(true);
    ref
      .afterClosed()
      .pipe(takeUntilDestroyed(this.destroy))
      .subscribe((result) => {
        if (this.memberDialog === ref) {
          this.memberDialog = null;
          this.operationDialogOpen.set(false);
        }
        if (this.destroy.destroyed || !this.writeConflict.isCurrent(key)) return;
        this.mode.set('none');
        if (!result) {
          this.cancelEditor();
          return;
        }
        if (result.kind === 'open') {
          this.openOperation(result.mode, [result.member]);
          return;
        }
        const previous = this.operationDraft();
        if (previous) this.rejectedOperation.set({ ...previous, mode, rows, result });
        const onConflict = () => this.reviewConflict(mode, rows, result, key);
        if (result.kind === 'edit') {
          this.mode.set('edit');
          this.perform(
            this.api.editAccess(result.member, result.change),
            'Membresía actualizada.',
            onConflict,
          );
          return;
        }
        this.mode.set(mode);
        const command = buildMemberBatchCommand(mode, result, this.isGlobal());
        if (command.kind === 'blocked') {
          if (command.clearRejected) this.rejectedOperation.set(null);
          this.mode.set('none');
          return;
        }
        this.performBatch(
          executeMemberBatch(this.api, command),
          command.mode,
          result.omitted,
          onConflict,
        );
      });
  }
  private reviewConflict(
    mode: MemberMode,
    rows: ManagedMember[],
    result: OperationResult,
    key: string,
  ): void {
    if (!this.writeConflict.isCurrent(key)) return;
    const previous = this.operationDraft();
    this.rejectedOperation.set({
      key,
      mode,
      rows,
      result,
      page: previous?.page ?? this.list.pageNumber,
      criteria: previous?.criteria ?? { ...this.list.criteria },
      size: previous?.size ?? this.pageSize,
    });
    this.reviewError.set('');
    this.pending.set(false);
    this.writeConflict.prepare(() => this.reviewMemberOperation());
  }

  reviewAccount(): void {
    const original = this.selected(),
      key = this.writeConflict.contextKey();
    if (
      !original ||
      !key ||
      this.mode() !== 'account' ||
      !this.writeConflict.blocked() ||
      this.pending() ||
      this.reviewing()
    )
      return;
    const draft = { ...this.personal };
    const stillCurrent = () =>
      this.mode() === 'account' &&
      this.selected() === original &&
      this.writeConflict.isCurrent(key) &&
      this.writeConflict.blocked() &&
      (Object.keys(draft) as (keyof typeof draft)[]).every(
        (field) => draft[field] === this.personal[field],
      );
    this.reviewError.set('');
    this.reviewing.set(true);
    loadEditableMemberAccount(this.api, original, (row) => this.canManage(row))
      .pipe(
        switchMap((latest) => {
          if (!stillCurrent()) return EMPTY;
          if (!latest) {
            this.reviewError.set(
              'No se recuperó la misma cuenta autorizada. El borrador se conserva.',
            );
            return EMPTY;
          }
          const plan = accountReviewPlan(accountFields(original), draft, accountFields(latest));
          return this.writeConflict.review(plan).pipe(map((values) => ({ latest, values })));
        }),
        takeUntilDestroyed(this.destroy),
        finalize(() => this.reviewing.set(false)),
      )
      .subscribe({
        next: ({ latest, values }) => {
          if (!stillCurrent() || !values) return;
          const result = reviewedAccount(accountFields(latest), values);
          if (!result) return;
          this.selected.set(latest);
          this.personal = result;
          this.writeConflict.reset();
          this.cdr.markForCheck();
        },
        error: (err: unknown) => {
          if (stillCurrent()) this.reviewError.set(problemMessage(err));
        },
      });
  }

  reviewMemberOperation(): void {
    const d = this.operationDraft();
    if (
      !d ||
      !this.writeConflict.blocked() ||
      this.pending() ||
      this.reviewing() ||
      this.memberDialog
    )
      return;
    const stillCurrent = () => this.operationDraft() === d && this.writeConflict.blocked();
    const finishReview = (title: string, message: string, success: boolean) => {
      this.reviewing.set(false);
      this.cancelEditor(false);
      this.writeConflict.inform(title, message, success, () => this.list.refresh());
    };
    const fail = (message: string) => {
      finishReview('No se puede continuar', message, false);
      return EMPTY;
    };
    this.reviewError.set('');
    this.reviewing.set(true);
    this.api
      .managedMembers(d.page, d.criteria, d.size)
      .pipe(
        switchMap((data) => {
          if (!stillCurrent()) return EMPTY;
          const review = prepareMemberReview(
            d,
            data,
            this.isGlobal(),
            (row) => this.canManage(row),
            describeMemberAccess,
          );
          if (review.kind === 'blocked') return fail(review.message);
          if (review.kind === 'alreadyReached') {
            finishReview('Operación ya realizada', review.message, true);
            return EMPTY;
          }
          const { rows, result, plan } = review;
          return this.writeConflict.review(plan).pipe(map((values) => ({ rows, result, values })));
        }),
        takeUntilDestroyed(this.destroy),
        finalize(() => this.reviewing.set(false)),
      )
      .subscribe({
        next: ({ rows, result, values }) => {
          if (!stillCurrent()) return;
          if (!values) {
            this.reviewing.set(false);
            this.cancelEditor();
            return;
          }
          const resolution = resolveMemberReview(
            d.mode,
            result,
            values,
            this.roleOptions().map((option) => option.value),
          );
          if (resolution.kind === 'invalid') {
            fail('No se pudo validar la configuración seleccionada.');
            return;
          }
          if (resolution.kind === 'cancelled') {
            this.reviewing.set(false);
            this.cancelEditor();
            return;
          }
          result = resolution.result;
          this.rejectedOperation.set({ ...d, rows, result });
          this.writeConflict.reset();
          // Review is complete, but the operation still requires an explicit submit in its editor.
          this.reviewing.set(false);
          this.openOperation(d.mode, rows, result);
        },
        error: (err: unknown) => {
          if (stillCurrent()) {
            this.reviewing.set(false);
            this.writeConflict.reject(
              problemMessage(err),
              true,
              () => this.reviewMemberOperation(),
              () => this.cancelEditor(),
            );
          }
        },
      });
  }

  save(): void {
    if (this.pending() || this.reviewing() || this.writeConflict.blocked()) return;
    this.error.set('');
    const permissions = this.role === Roles.operator ? this.permissions : [];
    const mode = this.mode();
    if (mode === 'create') {
      if (!this.valid()) return;
      this.pending.set(true);
      this.api
        .addMember(this.target, this.user, this.role, permissions)
        .pipe(
          takeUntilDestroyed(this.destroy),
          finalize(() => this.pending.set(false)),
        )
        .subscribe({
          next: (r) => {
            this.user.password = null;
            this.user.confirmarPassword = null;
            this.mode.set('none');
            if (r.invitacionEnviada === false)
              this.notifications.warning('Usuario creado', 'No se pudo entregar la invitación.');
            else this.notifications.success('Usuario creado correctamente');
            this.page(1);
          },
          error: (err) => this.error.set(problemMessage(err)),
        });
      return;
    }
    const m = this.selected();
    if (!m) return;
    if (mode === 'account') {
      if (!validPersonal(this.personal) || !m.version) return;
      this.perform(this.api.editAccount(m, this.personal), 'Cuenta actualizada.');
    }
  }
}
