import { foregroundRefreshEvents } from '../../shared/ui/foreground-refresh';
import { formatSessionRoles } from '../../layout/session-role-label';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatTableModule } from '@angular/material/table';
import { PaginationComponent } from '../../shared/ui/pagination.component';
import { readPageSize, writePageSize, validPageSize } from '../../shared/ui/page-preferences';
import { EMPTY, Subject, catchError, finalize, map, switchMap } from 'rxjs';
import { Organization, Paged } from '../../core/api/contracts';
import { OrganizationApi } from '../../core/api/organization.api';
import { AuthService } from '../../core/auth/auth.service';
import { ContextNavigationService } from '../../core/auth/context-navigation.service';
import { SessionStore } from '../../core/auth/session.store';

@Component({
  selector: 'app-organizations',
  standalone: true,
  imports: [
    RouterLink,
    MatButtonModule,
    MatProgressSpinnerModule,
    MatTableModule,
    PaginationComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: [
    `
    .organizations-table { min-width: 580px; }
    .org-name { font-weight: 650; }
    .organizations-table button { white-space: nowrap; }
    .org-total { color: var(--muted); margin-top: 14px; }
    .mfa-help { font-size: 13px; color: var(--muted); margin-top: -9px; }
  `,
  ],
  template: `
<section class="content organizations-page">
  <div class="page-heading">
    <span class="eyebrow">ESPACIO DE TRABAJO</span>
    <h1>Selecciona una organización</h1>
    <p>Elige el contexto autorizado con el que trabajarás.</p>
  </div>
  <p class="mfa-help">Las organizaciones se actualizan silenciosamente cada 60 segundos.</p>
  @if (isGlobal()) {
    <div class="notice">Administrador Global: puedes consultar organizaciones sin pertenecer a una empresa. Para ingresar a una empresa, debes cumplir las verificaciones de seguridad requeridas.</div>
  }

  @if (organizations(); as page) {
    @if (page.registros.length === 0 && !loadFailed()) {
      <div class="empty-panel">{{ isGlobal() ? 'No existen organizaciones activas.' : 'No hay membresías activas. Consulta con tu administrador.' }}</div>
    } @else if (page.registros.length > 0) {
      <div class="table-wrap">
        <table mat-table [dataSource]="page.registros" class="organizations-table orq-data-table" aria-label="Organizaciones disponibles">
          <ng-container matColumnDef="nombre">
            <th mat-header-cell *matHeaderCellDef>Organización</th>
            <td mat-cell *matCellDef="let org"><span class="org-name">{{org.nombre}}</span></td>
          </ng-container>
          <ng-container matColumnDef="rol">
            <th mat-header-cell *matHeaderCellDef>Rol</th>
            <td mat-cell *matCellDef="let org"><span class="role-pill">{{roleLabel(org.rol)}}</span></td>
          </ng-container>
          <ng-container matColumnDef="accion">
            <th mat-header-cell *matHeaderCellDef>Acción</th>
            <td mat-cell *matCellDef="let org"><button mat-flat-button type="button" [disabled]="pending()" (click)="select(org)" [attr.aria-label]="'Ingresar a ' + org.nombre">Ingresar</button></td>
          </ng-container>
          <tr mat-header-row *matHeaderRowDef="displayedColumns"></tr>
          <tr mat-row *matRowDef="let row; columns: displayedColumns;"></tr>
        </table>
      </div>
      <p class="org-total">{{page.totalRegistros}} organización(es) disponible(s).</p>
    }
  } @else if (!loadFailed()) {
    <mat-spinner diameter="36" aria-label="Consultando organizaciones" />
  }
  @if (error()) {
    <p role="alert" class="form-error">{{error()}}</p>
    @if (loadFailed()) { <button mat-stroked-button type="button" (click)="retry()">Reintentar listado</button> }
  }
  @if (currentPage()) {
    <app-pagination [page]="pageNumber()" [pages]="totalPages()" [total]="organizations()?.totalRegistros ?? 0"
      [size]="pageSize()" [busy]="pending()" (pageChange)="goToPage($event)" (sizeChange)="resize($event)"/>
  }
  <p class="support-note">¿Necesitas confirmar tu correo? <a routerLink="/auth/confirmar-correo">Confirmar correo</a></p>
  <button mat-button type="button" disabled>Solicitar correo de verificación</button><p class="mfa-help">Envío de correo temporalmente no disponible.</p>
</section>`,
})
export class OrganizationPickerComponent {
  private readonly api = inject(OrganizationApi);
  private readonly auth = inject(AuthService);
  private readonly context = inject(ContextNavigationService);
  private readonly session = inject(SessionStore);
  private readonly router = inject(Router);

  private readonly destroyRef = inject(DestroyRef);
  readonly roleLabel = (role: string) => formatSessionRoles([role]);
  readonly displayedColumns = ['nombre', 'rol', 'accion'];
  readonly pending = signal(false);
  readonly error = signal<string | null>(null);
  readonly loadFailed = signal(false);
  readonly isGlobal = signal(this.session.roles().includes('AdministradorGlobal'));
  readonly pageNumber = signal(1);
  readonly pageSize = signal(readPageSize('organization-picker'));
  readonly totalPages = signal(1);
  readonly currentPage = signal(false);
  readonly organizations = signal<Paged<Organization> | null>(null);

  private readonly listRequests = new Subject<{ page: number; silent: boolean }>();
  private listInFlight = false;
  private lastSilentRequestAt = 0;

  constructor() {
    this.listRequests
      .pipe(
        switchMap(({ page, silent }) => {
          this.listInFlight = true;
          if (!silent) {
            this.error.set(null);
            this.loadFailed.set(false);
          }
          const source = this.isGlobal()
            ? this.api.all(page, this.pageSize()).pipe(
                map((result) => ({
                  ...result,
                  registros: result.registros.map((org) => ({
                    organizacionId: org.id,
                    nombre: org.nombre,
                    rol: 'AdministradorGlobal',
                    permisos: '',
                  })),
                })),
              )
            : this.api.mine(page, this.pageSize());
          return source.pipe(
            catchError(() => {
              // El fallo de una consulta silenciosa nunca borra la tabla actual.
              if (!silent) {
                const previous = this.organizations();
                if (previous) this.pageNumber.set(previous.pagina);
                this.error.set(
                  'No fue posible cargar las organizaciones. Comprueba tus permisos y la conexión.',
                );
                this.loadFailed.set(true);
              }
              return EMPTY;
            }),
            finalize(() => {
              this.listInFlight = false;
            }),
          );
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => {
        const current = this.organizations();
        const unchanged =
          current !== null &&
          current.pagina === result.pagina &&
          current.tamanoPagina === result.tamanoPagina &&
          current.totalRegistros === result.totalRegistros &&
          current.totalPaginas === result.totalPaginas &&
          current.registros.length === result.registros.length &&
          current.registros.every((org, index) => {
            const other = result.registros[index];
            return (
              other !== undefined &&
              org.organizacionId === other.organizacionId &&
              org.nombre === other.nombre &&
              org.rol === other.rol &&
              JSON.stringify(org.permisos) === JSON.stringify(other.permisos)
            );
          });
        if (!unchanged) this.organizations.set(result);
        this.pageNumber.set(result.pagina);
        this.totalPages.set(Math.max(1, result.totalPaginas));
        this.currentPage.set(result.totalRegistros > 0);
        this.loadFailed.set(false);
        this.error.set(null);
      });

    this.load();
    foregroundRefreshEvents()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.load(true));
  }

  private load(silent = false): void {
    if (!this.session.loggedIn()) return;
    if (silent) {
      if (document.visibilityState !== 'visible' || this.pending() || this.listInFlight) return;
      const now = Date.now();
      if (now - this.lastSilentRequestAt < 10_000) return;
      this.lastSilentRequestAt = now;
    }
    // switchMap da prioridad a la navegación manual sobre respuestas antiguas.
    this.listRequests.next({ page: this.pageNumber(), silent });
  }

  goToPage(page: number): void {
    if (this.pending() || page < 1 || page > this.totalPages() || page === this.pageNumber())
      return;
    this.pageNumber.set(page);
    // Las filas anteriores permanecen visibles hasta recibir la página nueva.
    this.load();
  }

  resize(size: number): void {
    if (!validPageSize(size)) return;
    this.pageSize.set(size);
    writePageSize('organization-picker', size);
    this.pageNumber.set(1);
    this.load();
  }

  retry(): void {
    this.load();
  }

  requestConfirmation(): void {
    this.auth.sendEmailConfirmation().subscribe({
      next: () => this.error.set('Si el correo está pendiente, revisa la bandeja de entrada.'),
      error: () => this.error.set('No fue posible enviar la confirmación.'),
    });
  }

  select(org: Organization): void {
    if (this.pending()) return;
    this.pending.set(true);
    this.error.set(null);
    this.context.change(org.organizacionId).subscribe({
      next: () => {
        this.pending.set(false);
        void this.router.navigateByUrl('/dashboard');
      },
      error: () => {
        this.pending.set(false);
        this.error.set(
          'No fue posible ingresar a la organización. Comprueba que tu sesión esté activa y tengas permiso.',
        );
      },
    });
  }
}
