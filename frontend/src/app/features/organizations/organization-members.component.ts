import { foregroundRefreshEvents } from '../../shared/ui/foreground-refresh';
import { MatDialog } from '@angular/material/dialog';
import { CatalogSelectComponent } from '../../shared/ui/catalog-select.component';
import { PermissionPickerComponent } from '../../shared/ui/permission-picker.component';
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
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink, Router } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatMenuModule } from '@angular/material/menu';
import { finalize, Subject, switchMap, catchError, EMPTY, Observable } from 'rxjs';
import { Paged } from '../../core/api/contracts';
import {
  ManagedMember,
  ManagedFilter,
  OPERATOR_PERMISSIONS,
  UserBatchResult,
} from '../../core/api/organization-management.contracts';
import { OrganizationManagementApi } from '../../core/api/organization-management.api';
import { SessionStore } from '../../core/auth/session.store';
import { problemMessage } from '../../core/api/problem-message';
import {
  ProvisionFieldsComponent,
  newProvision,
  validProvision,
} from './provision-fields.component';
import { PersonalFieldsComponent } from '../../shared/ui/personal-fields.component';
import { newPersonal, validPersonal } from '../../core/api/personal-data';
@Component({
  selector: 'app-organization-members',
  standalone: true,
  imports: [
    CatalogSelectComponent,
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
  constructor() {
    this.requests
      .pipe(
        switchMap((silent) => {
          this.loading.set(true);
          if (!silent) this.error.set('');
          return this.api.managedMembers(this.pageNumber, this.criteria, this.pageSize).pipe(
            catchError((err) => {
              if (!silent) this.error.set(problemMessage(err));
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
  cancelEditor(): void {
    if (this.pending()) return;
    this.user.password = null;
    this.user.confirmarPassword = null;
    this.mode.set('none');
  }
  provisionChanged(): void {
    this.cdr.markForCheck();
  }
  resize(size: number): void {
    if (!validPageSize(size)) return;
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
  editAccount(m: ManagedMember): void {
    if (!this.canManage(m) || !m.version) return;
    this.selected.set(m);
    this.personal = newPersonal(m.datosPersonales);
    this.personal.telefono = m.telefono ?? this.personal.telefono;
    this.mode.set('account');
    this.error.set('');
    this.scrollEditor();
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
  private perform(request: Observable<unknown>, message: string): void {
    this.pending.set(true);
    this.error.set('');
    request
      .pipe(
        takeUntilDestroyed(this.destroy),
        finalize(() => this.pending.set(false)),
      )
      .subscribe({
        next: () => {
          this.mode.set('none');
          this.notifications.success(message);
          this.page(this.pageNumber);
        },
        error: (err) => {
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
  ): void {
    this.pending.set(true);
    this.error.set('');
    request
      .pipe(
        takeUntilDestroyed(this.destroy),
        finalize(() => this.pending.set(false)),
      )
      .subscribe({
        next: (result) => {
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
          this.mode.set('none');
          this.notifications.error('No se pudo completar la operación', problemMessage(err));
        },
      });
  }
  beginBatch(mode: BatchMode): void {
    if (!this.selection().length || this.pending()) return;
    this.openOperation(mode, this.selection());
  }
  private openOperation(mode: MemberMode, rows: ManagedMember[]): void {
    if (this.pending() || !rows.length || rows.some((m) => !this.canManage(m))) return;
    this.mode.set(mode);
    this.error.set('');
    this.notice.set('');
    this.dialog
      .open<MemberOperationDialogComponent, MemberDialogData, MemberDialogResult | null>(
        MemberOperationDialogComponent,
        {
          data: { mode, rows, global: this.isGlobal() },
          width: '680px',
          maxWidth: 'calc(100vw - 24px)',
          panelClass: 'orq-confirm-dialog',
          autoFocus: 'dialog',
        },
      )
      .afterClosed()
      .pipe(takeUntilDestroyed(this.destroy))
      .subscribe((result) => {
        this.mode.set('none');
        if (!result) return;
        if (result.kind === 'open') {
          this.openOperation(result.mode, [result.member]);
          return;
        }
        if (result.kind === 'edit') {
          this.mode.set('edit');
          this.perform(this.api.editAccess(result.member, result.change), 'Membresía actualizada.');
          return;
        }
        this.mode.set(mode);
        const selected = result.rows;
        if (mode === 'accountDisable' || mode === 'accountEnable') {
          if (!this.isGlobal()) {
            this.mode.set('none');
            return;
          }
          this.performBatch(
            this.api.accountState(
              [...new Set(selected.map((m) => m.usuarioId))],
              mode === 'accountEnable',
              result.reason,
            ),
            mode,
            result.omitted,
          );
          return;
        }
        if (mode === 'assign' || mode === 'disable' || mode === 'enable')
          this.performBatch(
            this.api.batch(
              selected.map((m) => ({ organizacionId: m.organizacionId, usuarioId: m.usuarioId })),
              mode === 'assign' ? result.target : null,
              mode === 'assign' ? null : mode === 'enable',
              result.reason,
            ),
            mode,
            result.omitted,
          );
        else this.mode.set('none');
      });
  }
  save(): void {
    if (this.pending()) return;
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
