import { RowSelectionDirective } from '../../shared/directives/row-selection.directive';
import { HttpErrorResponse } from '@angular/common/http';
import { foregroundRefreshEvents } from '../../shared/ui/foreground-refresh';
import { SortHeaderComponent } from '../../shared/ui/sort-header.component';
import { CatalogSelectComponent } from '../../shared/ui/catalog-select.component';
import { COUNTRIES, CURRENCIES, COMPANY_DOCUMENTS } from '../../shared/ui/form-catalogs';
import { GeographyService } from '../../shared/ui/geography.service';
import { NotificationService } from '../../shared/ui/notification.service';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { IconComponent } from '../../shared/ui/icon.component';
import { SkeletonComponent } from '../../shared/ui/skeleton.component';
import { StatusPillComponent } from '../../shared/ui/status-pill.component';
import { PaginationComponent } from '../../shared/ui/pagination.component';
import {
  ConfirmReasonComponent,
  ConfirmReasonData,
} from '../../shared/ui/confirm-reason.component';
import { readPageSize, writePageSize, validPageSize } from '../../shared/ui/page-preferences';
import { MatMenuModule } from '@angular/material/menu';
import { DatePipe } from '@angular/common';
import {
  EMPTY,
  Observable,
  of,
  throwError,
  Subject,
  switchMap,
  catchError,
  finalize,
  debounceTime,
  take,
  filter,
  map,
} from 'rxjs';
import { OrganizationManagementApi } from '../../core/api/organization-management.api';
import {
  AdminOrganization,
  OrganizationFilter,
  OrganizationBatchResult,
  OrganizationPage,
  OrganizationSelection,
} from '../../core/api/organization-management.contracts';
import { problemMessage } from '../../core/api/problem-message';
import { isWriteConflict, WriteConflict } from '../../shared/ui/write-conflict';
import {
  OperationResultData,
  OperationResultDialogComponent,
} from '../../shared/ui/operation-result-dialog.component';
import { ContextNavigationService } from '../../core/auth/context-navigation.service';
import { SessionStore } from '../../core/auth/session.store';
@Component({
  providers: [WriteConflict],
  selector: 'app-global-organizations',
  standalone: true,
  imports: [
    RowSelectionDirective,
    CatalogSelectComponent,
    SortHeaderComponent,
    FormsModule,
    RouterLink,
    MatButtonModule,
    MatMenuModule,
    DatePipe,
    IconComponent,
    SkeletonComponent,
    StatusPillComponent,
    PaginationComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './global-organizations.component.html',
  styleUrl: './global-organizations.component.css',
})
export class GlobalOrganizationsComponent {
  readonly writeConflict = inject(WriteConflict);
  readonly stateOptions = [
    { value: 'true', label: 'Activas' },
    { value: 'false', label: 'Inactivas' },
  ];
  readonly countries = COUNTRIES;
  readonly currencies = CURRENCIES;
  readonly kinds = COMPANY_DOCUMENTS;
  readonly geo = inject(GeographyService);
  changeCountry(value: string): void {
    if (value === this.country) return;
    this.country = value;
    this.city = '';
    this.geo.load(value || null);
  }
  cities() {
    return Array.from(
      new Set(
        this.geo
          .regions(this.country)
          .flatMap((r) => this.geo.cities(this.country, r.value).map((c) => c.value)),
      ),
    )
      .sort((a, b) => a.localeCompare(b, 'es'))
      .map((value) => ({ value, label: value }));
  }
  private readonly notifications = inject(NotificationService);
  private readonly api = inject(OrganizationManagementApi);
  private readonly context = inject(ContextNavigationService);
  private readonly dialog = inject(MatDialog);
  private readonly router = inject(Router);
  private readonly destroy = inject(DestroyRef);
  readonly session = inject(SessionStore);
  readonly data = signal<OrganizationPage | null>(null);
  readonly loading = signal(false);
  readonly pending = signal(false);
  readonly error = signal('');
  readonly selected = signal<AdminOrganization[]>([]);
  readonly disableCount = computed(() => this.selected().filter((o) => o.activa).length);
  readonly enableCount = computed(() => this.selected().filter((o) => !o.activa).length);
  readonly canDisable = computed(() => this.disableCount() > 0);
  readonly canEnable = computed(() => this.enableCount() > 0);
  readonly searchChanges = new Subject<string>();
  readonly confirming = signal(false);
  readonly operationBusy = computed(
    () => this.pending() || this.confirming() || this.writeConflict.presenting(),
  );
  pageSize = readPageSize('organizations');
  search = '';
  state = '';
  city = '';
  country = '';
  currency = '';
  kind = '';
  sort = 'nombre';
  direction: 'asc' | 'desc' = 'asc';
  private criteria: OrganizationFilter = {};
  private pageNumber = 1;
  private readonly requests = new Subject<boolean>();
  constructor() {
    this.requests
      .pipe(
        switchMap((silent) => {
          this.loading.set(true);
          if (!silent) this.error.set('');
          return this.api.list(this.pageNumber, this.criteria, this.pageSize).pipe(
            catchError((err) => {
              if (!silent) this.error.set(problemMessage(err));
              return EMPTY;
            }),
            finalize(() => this.loading.set(false)),
          );
        }),
        takeUntilDestroyed(this.destroy),
      )
      .subscribe((p) => {
        this.data.set(p);
        if (p.pagina > Math.max(1, p.totalPaginas)) {
          this.page(Math.max(1, p.totalPaginas));
        }
      });
    this.searchChanges.pipe(debounceTime(350), takeUntilDestroyed(this.destroy)).subscribe(() => {
      if (!this.operationBusy() && this.search.trim() !== this.criteria.busqueda) this.apply();
    });
    this.apply();
    foregroundRefreshEvents()
      .pipe(takeUntilDestroyed(this.destroy))
      .subscribe(() => {
        if (
          !this.operationBusy() &&
          !this.loading() &&
          !this.selected().length &&
          document.visibilityState === 'visible'
        )
          this.requests.next(true);
      });
  }
  load(): void {
    if (this.operationBusy()) return;
    this.selected.set([]);
    this.requests.next(false);
  }
  apply(): void {
    if (this.operationBusy()) return;
    this.criteria = {
      busqueda: this.search.trim(),
      activa: this.state === '' ? undefined : this.state === 'true',
      pais: this.country.trim().toUpperCase(),
      ciudad: this.city.trim(),
      moneda: this.currency.trim().toUpperCase(),
      tipoIdentificacion: this.kind.trim().toUpperCase(),
      ordenCampo: this.sort,
      ordenDireccion: this.direction,
    };
    this.pageNumber = 1;
    this.load();
  }
  reset(): void {
    if (this.operationBusy()) return;
    this.search = this.state = this.city = this.country = this.currency = this.kind = '';
    this.sort = 'nombre';
    this.direction = 'asc';
    this.apply();
  }
  sortBy(field: string): void {
    if (this.operationBusy()) return;
    this.direction = this.sort === field && this.direction === 'asc' ? 'desc' : 'asc';
    this.sort = field;
    this.apply();
  }
  page(p: number): void {
    if (this.operationBusy()) return;
    this.pageNumber = p;
    this.load();
  }
  enter(org: AdminOrganization): void {
    if (this.operationBusy() || !org.activa) return;
    if (this.session.organizationId() === org.id) {
      void this.router.navigateByUrl('/dashboard');
      return;
    }
    this.pending.set(true);
    this.context
      .change(org.id)
      .pipe(
        takeUntilDestroyed(this.destroy),
        finalize(() => this.pending.set(false)),
      )
      .subscribe({
        next: () => void this.router.navigateByUrl('/dashboard'),
        error: (err) => this.error.set(problemMessage(err)),
      });
  }
  activeFilterCount(): number {
    return [
      this.criteria.busqueda,
      this.criteria.activa !== undefined,
      this.criteria.ciudad,
      this.criteria.pais,
      this.criteria.moneda,
      this.criteria.tipoIdentificacion,
    ].filter(Boolean).length;
  }
  resize(size: number): void {
    if (this.operationBusy() || !validPageSize(size)) return;
    this.pageSize = size;
    writePageSize('organizations', size);
    this.page(1);
  }
  checked(org: AdminOrganization): boolean {
    return this.selected().some((x) => x.id === org.id);
  }
  allSelected(): boolean {
    const rows = this.data()?.registros ?? [];
    return rows.length > 0 && rows.every((o) => this.checked(o));
  }
  toggle(org: AdminOrganization): void {
    if (this.operationBusy() || this.loading()) return;
    this.selected.update((old) =>
      this.checked(org) ? old.filter((x) => x.id !== org.id) : [...old, org],
    );
  }
  toggleAll(): void {
    if (this.operationBusy() || this.loading()) return;
    this.selected.set(this.allSelected() ? [] : [...(this.data()?.registros ?? [])]);
  }
  beginState(org: AdminOrganization): void {
    this.beginBatch(!org.activa, [org]);
  }
  beginBatch(activa: boolean, rows: AdminOrganization[] = this.selected()): void {
    if (this.operationBusy() || this.loading() || !this.isGlobal()) return;
    // Freeze the explicit, eligible targets. A mixed selection must never invert a state.
    const targets = rows.filter((row) => row.activa !== activa);
    if (!targets.length) return;
    const key = this.writeConflict.contextKey();
    if (key === null) return;
    this.confirming.set(true);
    this.error.set('');
    this.executeBatch(targets, activa, key, '')
      .pipe(
        takeUntilDestroyed(this.destroy),
        finalize(() => {
          this.confirming.set(false);
          this.pending.set(false);
          this.selected.set([]);
          if (!this.destroy.destroyed && this.isCurrent(key) && !this.writeConflict.presenting()) {
            this.requests.next(true);
          }
        }),
      )
      .subscribe({
        next: (result) => {
          if (!this.isCurrent(key)) return;
          if (result === null) {
            this.inform(
              'Operación ya realizada',
              'Las organizaciones seleccionadas ya tienen el estado solicitado. No hay cambios pendientes.',
              true,
            );
            return;
          }
          this.notifications.success(
            activa
              ? 'Organizaciones reactivadas correctamente'
              : 'Organizaciones desactivadas correctamente',
            `${result.impacto.organizaciones} organización(es). ${result.impacto.cuentasDesactivadas} cuenta(s) desactivada(s), ${result.impacto.cuentasReactivadas} reactivada(s).`,
          );
        },
        error: (err: unknown) => {
          if (this.isCurrent(key)) this.inform('No se puede continuar', problemMessage(err), false);
        },
      });
  }

  private isGlobal(): boolean {
    return this.session.roles().includes('AdministradorGlobal');
  }

  private isCurrent(key: string): boolean {
    return this.isGlobal() && this.writeConflict.isCurrent(key);
  }

  private inform(title: string, message: string, success: boolean): void {
    this.writeConflict.inform(title, message, success, () => this.requests.next(true));
  }

  /** Each write requires a fresh impact and an explicit confirmation. A 409 never replays it. */
  private executeBatch(
    rows: AdminOrganization[],
    activa: boolean,
    key: string,
    initialReason: string,
    recoverPreview = true,
  ): Observable<OrganizationBatchResult | null> {
    const selection: OrganizationSelection[] = rows.map((row) => ({
      id: row.id,
      rowVersion: row.rowVersion,
    }));
    let confirmedReason = initialReason;
    let writing = false;
    return this.api.stateImpact(selection, activa).pipe(
      switchMap((impact) => {
        if (!this.isCurrent(key)) return EMPTY;
        const data: ConfirmReasonData = {
          title: `${activa ? 'Reactivar' : 'Desactivar'} ${rows.length === 1 ? 'organización' : rows.length + ' organizaciones'}`,
          description: activa
            ? 'Se restablecerán únicamente los accesos suspendidos por organización. Los bloqueos individuales se conservan.'
            : 'Se bloqueará el acceso empresarial. Las cuentas con otras organizaciones activas conservarán sus accesos autorizados.',
          confirmLabel: activa ? 'Confirmar reactivación' : 'Confirmar desactivación',
          items: rows.map((row) => row.nombre),
          facts: [
            { label: 'Usuarios afectados', value: impact.usuariosAfectados },
            { label: 'Cuentas que conservan acceso', value: impact.cuentasConAcceso },
            {
              label: activa ? 'Cuentas a reactivar' : 'Cuentas a desactivar',
              value: activa ? impact.cuentasReactivadas : impact.cuentasDesactivadas,
            },
          ],
          danger: !activa,
          initialReason,
        };
        return this.dialog
          .open<ConfirmReasonComponent, ConfirmReasonData, string | null>(ConfirmReasonComponent, {
            data,
            width: '550px',
            maxWidth: '95vw',
            panelClass: 'orq-confirm-dialog',
          })
          .afterClosed()
          .pipe(
            take(1),
            filter((reason): reason is string => typeof reason === 'string' && !!reason.trim()),
            map((reason) => reason.trim()),
          );
      }),
      switchMap((reason) => {
        if (!this.isCurrent(key)) return EMPTY;
        confirmedReason = reason;
        writing = true;
        this.pending.set(true);
        return this.api.batchState(selection, activa, reason);
      }),
      catchError((err: unknown) => {
        this.pending.set(false);
        if (!this.isCurrent(key)) return EMPTY;
        if (!isWriteConflict(err)) {
          return throwError(() => err);
        }
        // Preview can reject business rules as well as stale versions. Re-read only
        // the frozen IDs, regardless of page/filter; unchanged versions are not a merge.
        return this.readSelection(
          selection.map((row) => row.id),
          key,
        ).pipe(
          switchMap((page) => {
            if (!this.isCurrent(key)) return EMPTY;
            const current = new Map(page.registros.map((row) => [row.id, row]));
            const complete =
              page.pagina === 1 &&
              page.totalRegistros === rows.length &&
              page.registros.length === rows.length &&
              rows.every((row) => !!current.get(row.id)?.rowVersion);
            if (!complete) {
              this.inform(
                'No se puede continuar',
                'No se recuperó la selección completa. No se realizará ningún cambio adicional.',
                false,
              );
              return EMPTY;
            }
            const versions = new Map(rows.map((row) => [row.id, row.rowVersion]));
            const remaining = rows
              .map((row) => current.get(row.id))
              .filter((row): row is AdminOrganization => !!row && row.activa !== activa);
            if (!remaining.length) return of(null);
            const changed =
              remaining.length !== rows.length ||
              remaining.some((row) => versions.get(row.id) !== row.rowVersion);
            if (!changed || (!writing && !recoverPreview)) return throwError(() => err);
            // At most one automatic preview recovery per attempt. Any new write
            // follows a new confirmation; no new target can enter the operation.
            return this.executeBatch(remaining, activa, key, confirmedReason, false);
          }),
        );
      }),
    );
  }

  private readSelection(ids: string[], key: string): Observable<OrganizationPage> {
    return this.api.stateSelection(ids).pipe(
      catchError((err: unknown) => {
        if (!this.isCurrent(key)) return EMPTY;
        if (
          !(err instanceof HttpErrorResponse) ||
          (err.status !== 0 && err.status !== 429 && err.status < 500)
        ) {
          return throwError(() => err);
        }
        // The reason and target IDs stay in the enclosing operation. Retry only the read.
        const data: OperationResultData = {
          success: false,
          conflict: true,
          title: 'No se pudo consultar el estado actual',
          description: problemMessage(err),
          reviewAvailable: true,
          cancelLabel: 'Descartar operación',
          reviewLabel: 'Volver a consultar',
          reviewHint: 'Se conservan la selección y el motivo. No se repetirá ninguna escritura.',
        };
        return this.dialog
          .open<OperationResultDialogComponent, OperationResultData, boolean | 'review'>(
            OperationResultDialogComponent,
            { data, width: '580px', maxWidth: '95vw', panelClass: 'orq-confirm-dialog' },
          )
          .afterClosed()
          .pipe(
            take(1),
            switchMap((result) =>
              result === 'review' && this.isCurrent(key) ? this.readSelection(ids, key) : EMPTY,
            ),
          );
      }),
    );
  }
}
