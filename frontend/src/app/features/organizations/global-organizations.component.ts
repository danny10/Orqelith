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
  OrganizationPage,
  OrganizationSelection,
} from '../../core/api/organization-management.contracts';
import { problemMessage } from '../../core/api/problem-message';
import { ContextNavigationService } from '../../core/auth/context-navigation.service';
import { SessionStore } from '../../core/auth/session.store';
@Component({
  selector: 'app-global-organizations',
  standalone: true,
  imports: [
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
  readonly canDisable = computed(
    () => this.selected().length > 0 && this.selected().every((o) => o.activa),
  );
  readonly canEnable = computed(
    () => this.selected().length > 0 && this.selected().every((o) => !o.activa),
  );
  readonly searchChanges = new Subject<string>();
  readonly confirming = signal(false);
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
      if (!this.confirming() && !this.pending() && this.search.trim() !== this.criteria.busqueda)
        this.apply();
    });
    this.apply();
    foregroundRefreshEvents()
      .pipe(takeUntilDestroyed(this.destroy))
      .subscribe(() => {
        if (
          !this.pending() &&
          !this.confirming() &&
          !this.loading() &&
          !this.selected().length &&
          document.visibilityState === 'visible'
        )
          this.requests.next(true);
      });
  }
  load(): void {
    this.selected.set([]);
    this.requests.next(false);
  }
  apply(): void {
    if (this.pending() || this.confirming()) return;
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
    if (this.pending() || this.confirming()) return;
    this.search = this.state = this.city = this.country = this.currency = this.kind = '';
    this.sort = 'nombre';
    this.direction = 'asc';
    this.apply();
  }
  sortBy(field: string): void {
    if (this.pending() || this.confirming()) return;
    this.direction = this.sort === field && this.direction === 'asc' ? 'desc' : 'asc';
    this.sort = field;
    this.apply();
  }
  page(p: number): void {
    if (this.pending() || this.confirming()) return;
    this.pageNumber = p;
    this.load();
  }
  enter(org: AdminOrganization): void {
    if (this.pending() || this.confirming() || !org.activa) return;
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
    if (!validPageSize(size)) return;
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
    if (this.pending() || this.confirming() || this.loading()) return;
    this.selected.update((old) =>
      this.checked(org) ? old.filter((x) => x.id !== org.id) : [...old, org],
    );
  }
  toggleAll(): void {
    if (this.pending() || this.confirming() || this.loading()) return;
    this.selected.set(this.allSelected() ? [] : [...(this.data()?.registros ?? [])]);
  }
  beginState(org: AdminOrganization): void {
    this.beginBatch(!org.activa, [org]);
  }
  beginBatch(activa: boolean, rows: AdminOrganization[] = this.selected()): void {
    if (
      this.pending() ||
      this.confirming() ||
      this.loading() ||
      !rows.length ||
      rows.some((o) => o.activa === activa)
    )
      return;
    this.confirming.set(true);
    this.error.set('');
    const seleccion: OrganizationSelection[] = rows.map((o) => ({
      id: o.id,
      rowVersion: o.rowVersion,
    }));
    this.api
      .stateImpact(seleccion, activa)
      .pipe(
        switchMap((impact) => {
          const data: ConfirmReasonData = {
            title: `${activa ? 'Reactivar' : 'Desactivar'} ${rows.length === 1 ? 'organización' : rows.length + ' organizaciones'}`,
            description: activa
              ? 'Se restablecerán únicamente los accesos suspendidos por organización. Los bloqueos individuales se conservan.'
              : 'Se bloqueará el acceso empresarial. Las cuentas con otras organizaciones activas conservarán sus accesos autorizados.',
            confirmLabel: activa ? 'Confirmar reactivación' : 'Confirmar desactivación',
            items: rows.map((o) => o.nombre),
            facts: [
              { label: 'Usuarios afectados', value: impact.usuariosAfectados },
              { label: 'Cuentas que conservan acceso', value: impact.cuentasConAcceso },
              {
                label: activa ? 'Cuentas a reactivar' : 'Cuentas a desactivar',
                value: activa ? impact.cuentasReactivadas : impact.cuentasDesactivadas,
              },
            ],
            danger: !activa,
          };
          return this.dialog
            .open<ConfirmReasonComponent, ConfirmReasonData, string | null>(
              ConfirmReasonComponent,
              { data, width: '550px', maxWidth: '95vw', panelClass: 'orq-confirm-dialog' },
            )
            .afterClosed()
            .pipe(
              take(1),
              filter((reason): reason is string => typeof reason === 'string' && !!reason.trim()),
              map((reason) => reason.trim()),
            );
        }),
        switchMap((reason) => {
          this.pending.set(true);
          return this.api.batchState(seleccion, activa, reason);
        }),
        takeUntilDestroyed(this.destroy),
        finalize(() => {
          this.confirming.set(false);
          this.pending.set(false);
        }),
      )
      .subscribe({
        next: (result) => {
          this.notifications.success(
            activa
              ? 'Organizaciones reactivadas correctamente'
              : 'Organizaciones desactivadas correctamente',
            `${result.impacto.organizaciones} organización(es). ${result.impacto.cuentasDesactivadas} cuenta(s) desactivada(s), ${result.impacto.cuentasReactivadas} reactivada(s).`,
          );
          this.pending.set(false);
          this.confirming.set(false);
          this.load();
        },
        error: (err) => {
          this.notifications.error('No se pudo completar la operación', problemMessage(err));
        },
      });
  }
}
