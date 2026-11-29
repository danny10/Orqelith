import { RowSelectionDirective } from '../../shared/directives/row-selection.directive';
import { foregroundRefreshEvents } from '../../shared/ui/foreground-refresh';
import { MatDialog, MatDialogRef } from '@angular/material/dialog';
import { CatalogSelectComponent } from '../../shared/ui/catalog-select.component';
import {
  PERMISSION_GROUPS,
  PermissionPickerComponent,
} from '../../shared/ui/permission-picker.component';
import {
  BatchMode,
  MemberMode,
  MemberDialogData,
  MemberDialogResult,
  MemberOperationDialogComponent,
  membershipsOf,
  memberKey,
} from './member-operation-dialog.component';
import { batchResultMessage } from './member-batch-result';
import { NotificationService } from '../../shared/ui/notification.service';
import { IconComponent } from '../../shared/ui/icon.component';
import { StatusPillComponent } from '../../shared/ui/status-pill.component';
import { SkeletonComponent } from '../../shared/ui/skeleton.component';
import { PaginationComponent } from '../../shared/ui/pagination.component';
import { SortHeaderComponent } from '../../shared/ui/sort-header.component';
import { OrganizationSelectComponent } from '../../shared/ui/organization-select.component';
import { readPageSize, writePageSize, validPageSize } from '../../shared/ui/page-preferences';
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
import { finalize, Subject, switchMap, catchError, EMPTY, Observable, filter, map } from 'rxjs';
import { Paged } from '../../core/api/contracts';
import {
  ManagedMember,
  MemberChange,
  ManagedFilter,
  OPERATOR_PERMISSIONS,
  UserBatchResult,
} from '../../core/api/organization-management.contracts';
import { OrganizationManagementApi } from '../../core/api/organization-management.api';
import { SessionStore } from '../../core/auth/session.store';
import { problemMessage } from '../../core/api/problem-message';
import { isWriteConflict, WriteConflict } from '../../shared/ui/write-conflict';
import { ConflictNoticeComponent } from '../../shared/ui/conflict-notice.component';
import { MergePlan, planMerge } from '../../shared/ui/concurrency-merge';
import {
  accountFields,
  accountReviewPlan,
  batchStateAlreadyReached,
  findEditableAccount,
  memberAccessPlan,
  refreshMemberSelection,
  reviewedAccount,
  sameMemberIdentity,
} from './member-conflict';
import {
  ProvisionFieldsComponent,
  newProvision,
  validProvision,
} from './provision-fields.component';
import { PersonalFieldsComponent } from '../../shared/ui/personal-fields.component';
import { newPersonal, validPersonal } from '../../core/api/personal-data';
type OperationResult = Exclude<MemberDialogResult, { kind: 'open' }>;
type RejectedOperation = {
  key: string;
  mode: MemberMode;
  rows: ManagedMember[];
  result: OperationResult;
  page: number;
  criteria: ManagedFilter;
  size: number;
};
@Component({
  providers: [WriteConflict],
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
  styleUrl: './organization-members.component.css',
})
export class OrganizationMembersComponent {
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
  readonly isGlobal = computed(() => this.session.roles().includes('AdministradorGlobal'));
  readonly id = this.route.snapshot.paramMap.get('id') ?? '';
  readonly data = signal<Paged<ManagedMember> | null>(null);
  readonly error = signal('');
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
  readonly loading = signal(false);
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
  readonly selection = signal<ManagedMember[]>([]);
  readonly allowed = OPERATOR_PERMISSIONS;
  readonly membershipsOf = membershipsOf;
  readonly roleOptions = computed(() => [
    { value: 'Operador', label: 'Operador' },
    ...(this.isGlobal()
      ? [
          { value: 'Consulta', label: 'Consulta' },
          { value: 'AdministradorEmpresa', label: 'Administrador Empresa' },
        ]
      : []),
  ]);
  readonly filterRoles = [
    { value: 'AdministradorEmpresa', label: 'Administrador Empresa' },
    { value: 'Operador', label: 'Operador' },
    { value: 'Consulta', label: 'Consulta' },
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
  role = 'Operador';
  permissions: string[] = [];
  user = newProvision();
  target = '';
  personal = newPersonal();
  readonly validPersonal = validPersonal;
  sort = 'nombre';
  direction: 'asc' | 'desc' = 'asc';
  pageSize = readPageSize('members');
  private criteria: ManagedFilter = {};
  private pageNumber = 1;
  private readonly requests = new Subject<boolean>();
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
        else this.requests.next(true);
      });
    });
    this.requests
      .pipe(
        switchMap((silent) => {
          const key = this.writeConflict.contextKey();
          if (key === null) return EMPTY;
          this.loading.set(true);
          if (!silent) this.error.set('');
          return this.api.managedMembers(this.pageNumber, this.criteria, this.pageSize).pipe(
            filter(() => this.writeConflict.isCurrent(key)),
            catchError((err) => {
              if (!silent && this.writeConflict.isCurrent(key)) this.error.set(problemMessage(err));
              return EMPTY;
            }),
            finalize(() => this.loading.set(false)),
          );
        }),
        takeUntilDestroyed(this.destroy),
      )
      .subscribe((r) => {
        this.data.set(r);
        if (r.pagina > Math.max(1, r.totalPaginas)) this.page(Math.max(1, r.totalPaginas));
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
          this.requests.next(true);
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
    if (refresh) this.requests.next(true);
  }
  provisionChanged(): void {
    this.cdr.markForCheck();
  }
  resize(size: number): void {
    if (!validPageSize(size) || this.mode() !== 'none') return;
    this.pageSize = size;
    writePageSize('members', size);
    this.page(1);
  }
  page(p: number): void {
    this.pageNumber = p;
    this.selection.set([]);
    this.requests.next(false);
  }
  searchMembers(): void {
    if (this.mode() !== 'none') return;
    this.criteria = {
      agruparUsuarios: this.isGlobal() && !this.id && !this.filterOrg,
      organizacionId: this.id || this.filterOrg || undefined,
      busqueda: this.query.trim(),
      rol: this.filterRole,
      activa: this.state === '' ? undefined : this.state === 'true',
      usuarioActivo:
        this.accountStateFilter === '' ? undefined : this.accountStateFilter === 'true',
      ordenCampo: this.sort,
      ordenDireccion: this.direction,
    };
    this.page(1);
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
      m.usuarioId !== this.session.tokens()?.userId && (this.isGlobal() || m.rol === 'Operador')
    );
  }
  key(m: ManagedMember): string {
    return m.membresias?.length ? m.usuarioId : memberKey(m);
  }
  origin(m: ManagedMember): ManagedMember {
    return membershipsOf(m).find((x) => x.organizacionId === m.organizacionOrigenId) ?? m;
  }
  roleName(role: string): string {
    return role === 'AdministradorEmpresa' ? 'Administrador Empresa' : role;
  }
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
    return this.selection().some((x) => this.key(x) === this.key(m));
  }
  toggleSelected(m: ManagedMember): void {
    if (!this.canManage(m) || this.pending()) return;
    this.selection.update((old) =>
      this.checked(m) ? old.filter((x) => this.key(x) !== this.key(m)) : [...old, m],
    );
  }
  allSelected(): boolean {
    const rows = this.data()?.registros.filter((m) => this.canManage(m)) ?? [];
    return rows.length > 0 && rows.every((m) => this.checked(m));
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
    this.role = 'Operador';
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
  private loadEditableAccount(member: ManagedMember): Observable<ManagedMember | null> {
    return this.api
      .managedMembers(
        1,
        {
          organizacionId: member.organizacionId,
          busqueda: member.email ?? undefined,
          agruparUsuarios: false,
        },
        100,
      )
      .pipe(
        map((data) => {
          const latest = findEditableAccount(member, data.registros);
          return latest && this.canManage(latest) ? latest : null;
        }),
      );
  }
  editAccount(m: ManagedMember): void {
    const key = this.writeConflict.contextKey();
    if (!key || !this.canManage(m) || !m.version || this.pending() || this.mode() !== 'none')
      return;
    this.writeConflict.reset();
    this.pending.set(true);
    this.error.set('');
    this.loadEditableAccount(m)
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
  private perform(
    request: Observable<unknown>,
    message: string,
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
        next: () => {
          if (!this.writeConflict.isCurrent(key)) return;
          this.rejectedOperation.set(null);
          this.writeConflict.reset();
          this.mode.set('none');
          this.notifications.success(message);
          this.page(this.pageNumber);
        },
        error: (err) => {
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
              if (this.mode() !== 'account') this.page(this.pageNumber);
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
          if (this.mode() !== 'account') {
            this.mode.set('none');
            this.notifications.error('No se pudo completar la operación', problemMessage(err));
          } else this.error.set(problemMessage(err));
        },
      });
  }
  private performBatch(
    request: Observable<UserBatchResult>,
    mode: BatchMode,
    localOmitted: number,
    onConflict: (err: unknown) => void,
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
          if (!result) {
            this.notifications.warning(
              'Resultado sin resumen',
              'El servidor no devolvió las cantidades. Actualiza el listado y verifica que las APIs tengan la misma versión.',
            );
            this.page(this.pageNumber);
            return;
          }
          const description = batchResultMessage(result, mode, localOmitted);
          if (result.procesados === 0)
            this.notifications.success('Sin cambios de estado', description);
          else this.notifications.success('Operación completada', description);
          this.page(this.pageNumber);
        },
        error: (err) => {
          if (!this.writeConflict.isCurrent(key)) return;
          if (isWriteConflict(err)) {
            onConflict(err);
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
          this.mode.set('none');
          this.notifications.error('No se pudo completar la operación', problemMessage(err));
        },
      });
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
        const selected = result.rows;
        if (mode === 'accountDisable' || mode === 'accountEnable') {
          if (!this.isGlobal()) {
            this.rejectedOperation.set(null);
            this.mode.set('none');
            return;
          }
          this.performBatch(
            this.api.accountState(selected, mode === 'accountEnable', result.reason),
            mode,
            result.omitted,
            onConflict,
          );
          return;
        }
        if (mode === 'assign' || mode === 'disable' || mode === 'enable')
          this.performBatch(
            this.api.batch(
              selected.map((m) => ({
                organizacionId: m.organizacionId,
                usuarioId: m.usuarioId,
                membresiaVersion: m.membresiaVersion ?? null,
              })),
              mode === 'assign' ? result.target : null,
              mode === 'assign' ? null : mode === 'enable',
              result.reason,
            ),
            mode,
            result.omitted,
            onConflict,
          );
        else this.mode.set('none');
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
      page: previous?.page ?? this.pageNumber,
      criteria: previous?.criteria ?? { ...this.criteria },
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
    this.loadEditableAccount(original)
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

  private describeAccess(change: MemberChange): string {
    const remaining = new Set(change.permisos);
    const groups = PERMISSION_GROUPS.flatMap((group) => {
      const labels = group.items
        .filter((item) => remaining.delete(item.key))
        .map((item) => item.label);
      return labels.length ? [`${group.name}: ${labels.join(', ')}`] : [];
    });
    if (remaining.size) groups.push(`Permisos no identificados: ${remaining.size}`);
    return [
      `${this.roleName(change.rol)} · ${change.activa ? 'Activa' : 'Inactiva'}`,
      ...(groups.length ? groups : ['Sin permisos específicos']),
    ].join('\n');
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
      this.writeConflict.inform(title, message, success, () => this.requests.next(true));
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
          if (data.pagina !== d.page)
            return fail('La página consultada cambió. El borrador se conserva.');
          const members = data.registros.flatMap(membershipsOf);
          const current = (original: ManagedMember) =>
            members.find((row) => sameMemberIdentity(original, row));
          let plan: MergePlan<string>;
          let rows: ManagedMember[];
          let result: OperationResult;
          if (d.result.kind === 'edit') {
            const latest = current(d.result.member);
            if (
              !latest?.membresiaVersion ||
              !this.canManage(latest) ||
              latest.organizacionActiva === false
            )
              return fail('No se recuperó la misma membresía autorizada.');
            rows = [latest];
            result = { ...d.result, member: latest };
            plan = memberAccessPlan(d.result.member, d.result.change, latest, (change) =>
              this.describeAccess(change),
            );
          } else {
            const previous = d.result;
            const accountMode = d.mode === 'accountDisable' || d.mode === 'accountEnable';
            if (accountMode && !this.isGlobal())
              return fail('Ya no tienes autorización para gestionar cuentas.');
            const chosen = refreshMemberSelection(
              previous.rows,
              accountMode ? data.registros : members,
              accountMode,
            );
            if (!chosen)
              return fail('No se recuperó la selección completa. No se aplicará un lote parcial.');
            const eligible = (row: ManagedMember) =>
              this.canManage(row) &&
              (accountMode
                ? !!row.version &&
                  (d.mode === 'accountEnable'
                    ? !row.usuarioActivo
                    : row.usuarioActivo || row.suspendidoPorOrganizacion === true)
                : !!row.membresiaVersion &&
                  row.organizacionActiva !== false &&
                  (d.mode === 'assign'
                    ? row.activa && row.usuarioActivo
                    : d.mode === 'enable'
                      ? !row.activa
                      : row.activa));
            const alreadyReached = (row: ManagedMember) =>
              this.canManage(row) &&
              (accountMode
                ? !!row.version
                : !!row.membresiaVersion && row.organizacionActiva !== false) &&
              batchStateAlreadyReached(d.mode, row);
            if (!chosen.every((row) => eligible(row) || alreadyReached(row)))
              return fail(
                'Al menos un registro dejó de ser elegible o perdió su versión. No se modificará parcialmente el lote.',
              );
            const selectedUsers = new Set(chosen.map((row) => row.usuarioId));
            rows = accountMode
              ? chosen
              : data.registros.filter(
                  (row) =>
                    selectedUsers.has(row.usuarioId) &&
                    membershipsOf(row).some((member) =>
                      chosen.some((selected) => sameMemberIdentity(selected, member)),
                    ),
                );
            if (
              d.mode === 'assign' &&
              rows.some((row) =>
                membershipsOf(row).some((member) => member.organizacionId === previous.target),
              )
            )
              return fail(
                'Al menos una cuenta ya está asociada al destino. No se repetirá la asignación.',
              );
            if (chosen.every(alreadyReached)) {
              finishReview(
                'Operación ya realizada',
                'Todos los registros seleccionados ya tienen el estado solicitado. No se enviará otra modificación.',
                true,
              );
              return EMPTY;
            }
            result = { ...previous, rows: chosen };
            const display = (row: ManagedMember) =>
              accountMode
                ? row.usuarioActivo
                  ? 'Cuenta activa'
                  : row.suspendidoPorOrganizacion
                    ? 'Suspendida por organización'
                    : 'Cuenta inactiva'
                : this.describeAccess({
                    rol: row.rol,
                    permisos: row.permisos.split(',').filter(Boolean),
                    activa: row.activa,
                  });
            plan = planMerge<string>(
              chosen.flatMap((row, index) =>
                alreadyReached(row)
                  ? []
                  : [
                      {
                        key: String(index),
                        label: `${row.nombreCompleto} · ${row.organizacion}`,
                        original: ['original'],
                        draft: ['confirm'],
                        current: ['current'],
                        originalDisplay: display(previous.rows[index]),
                        draftDisplay: 'Confirmar la operación con los datos actuales',
                        currentDisplay: display(row),
                        requireChoice: true,
                      },
                    ],
              ),
            );
          }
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
          if (result.kind === 'edit') {
            const tuple = values.get('access');
            const role = tuple?.[0],
              permissions = tuple?.[1],
              active = tuple?.[2];
            if (
              typeof role !== 'string' ||
              typeof permissions !== 'string' ||
              typeof active !== 'boolean' ||
              !this.roleOptions().some((option) => option.value === role)
            ) {
              fail('No se pudo validar la configuración seleccionada.');
              return;
            }
            result = {
              ...result,
              change: {
                rol: role,
                permisos: permissions.split(',').filter(Boolean),
                activa: active,
              },
            };
          } else if (
            result.rows.some(
              (row, index) =>
                !batchStateAlreadyReached(d.mode, row) &&
                values.get(String(index))?.[0] !== 'confirm',
            )
          ) {
            this.reviewing.set(false);
            this.cancelEditor();
            return;
          }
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
    const permissions = this.role === 'Operador' ? this.permissions : [];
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
