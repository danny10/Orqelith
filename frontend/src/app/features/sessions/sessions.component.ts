import { IconComponent } from '../../shared/ui/icon.component';
import { foregroundRefreshEvents } from '../../shared/ui/foreground-refresh';
import { NotificationService } from '../../shared/ui/notification.service';
import { SkeletonComponent } from '../../shared/ui/skeleton.component';
import { readPageSize, writePageSize } from '../../shared/ui/page-preferences';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import {
  MAT_DIALOG_DATA,
  MatDialog,
  MatDialogModule,
  MatDialogRef,
} from '@angular/material/dialog';
import { MatButtonModule } from '@angular/material/button';
import { PaginationComponent } from '../../shared/ui/pagination.component';
import { MatSortModule, Sort } from '@angular/material/sort';
import { MatTableModule } from '@angular/material/table';
import { Router } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { EMPTY, Subject, catchError, filter, finalize, switchMap, take } from 'rxjs';
import { UserSession } from '../../core/api/contracts';
import { AuthService } from '../../core/auth/auth.service';

interface ConfirmData {
  title: string;
  description: string;
  confirmLabel: string;
}

@Component({
  selector: 'app-session-confirm',
  standalone: true,
  imports: [IconComponent, MatDialogModule, MatButtonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h2 mat-dialog-title><app-icon name="lock"/> {{ data.title }}</h2>
    <mat-dialog-content><p>{{ data.description }}</p></mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-button type="button" [mat-dialog-close]="false">Cancelar</button>
      <button mat-flat-button type="button" [mat-dialog-close]="true">{{ data.confirmLabel }}</button>
    </mat-dialog-actions>
  `,
})
export class SessionConfirmComponent {
  readonly data = inject<ConfirmData>(MAT_DIALOG_DATA);
  readonly dialogRef = inject(MatDialogRef<SessionConfirmComponent, boolean>);
}

@Component({
  selector: 'app-sessions',
  standalone: true,
  imports: [MatButtonModule, PaginationComponent, MatSortModule, MatTableModule, SkeletonComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="content sessions-page">
      <div class="page-heading">
        <span class="eyebrow">SEGURIDAD</span>
        <h1>Mis sesiones</h1>
        <p>Sesiones autorizadas de tu cuenta. El vencimiento mostrado es el límite absoluto; la inactividad puede cerrar la sesión antes.</p>
      </div>
      <div class="sessions-table-toolbar">
        <span class="sessions-auto">Actualización silenciosa cada 60 segundos</span>
        <button mat-stroked-button type="button" (click)="revokeAll()" [disabled]="pending()">Cerrar todas las sesiones</button>
      </div>
      @if (error()) {
        <div class="sessions-error" role="alert">{{ error() }}
          <button mat-button type="button" (click)="load()">Reintentar</button>
        </div>
      }
      @if(initialLoading()){<app-skeleton label="Consultando sesiones" [rows]="4"/>}
      <div class="table-wrap sessions-table-wrapper" [attr.aria-busy]="initialLoading()">
        <table class="orq-data-table" mat-table matSort [dataSource]="sessions()"
               [matSortActive]="sortField()" [matSortDirection]="sortDirection()"
               (matSortChange)="changeSort($event)" aria-label="Sesiones de usuario">
          <ng-container matColumnDef="sesion">
            <th mat-header-cell *matHeaderCellDef>Sesión</th>
            <td mat-cell *matCellDef="let item">
              <strong>{{ isCurrent(item) ? 'Sesión de este dispositivo' : 'Otra sesión' }}</strong>
              @if (isCurrent(item)) { <span class="session-current">Actual</span> }
            </td>
          </ng-container>
          <ng-container matColumnDef="fechaCreacionUtc">
            <th mat-header-cell *matHeaderCellDef mat-sort-header>Creada</th>
            <td mat-cell *matCellDef="let item">{{ formatDate(item.fechaCreacionUtc) }}</td>
          </ng-container>
          <ng-container matColumnDef="expiraUtc">
            <th mat-header-cell *matHeaderCellDef mat-sort-header>Vence</th>
            <td mat-cell *matCellDef="let item">{{ formatDate(item.expiraUtc) }}</td>
          </ng-container>
          <ng-container matColumnDef="action">
            <th mat-header-cell *matHeaderCellDef>Acción</th>
            <td mat-cell *matCellDef="let item">
              <button mat-stroked-button type="button" [disabled]="pending()" (click)="revoke(item)">
                {{ isCurrent(item) ? 'Cerrar esta sesión' : 'Revocar' }}
              </button>
            </td>
          </ng-container>
          <tr mat-header-row *matHeaderRowDef="columns"></tr>
          <tr mat-row *matRowDef="let row; columns: columns"></tr>
        </table>
        @if (initialLoading() && sessions().length === 0) { <p class="sessions-hint" aria-live="polite">Consultando sesiones…</p> }
        @if (!initialLoading() && sessions().length === 0 && !error()) { <p class="sessions-hint">No hay sesiones activas.</p> }
      </div>
      <app-pagination [page]="page()" [pages]="Math.ceil(total()/pageSize())" [total]="total()"
        [size]="pageSize()" [busy]="initialLoading()" (pageChange)="changePage($event)" (sizeChange)="changeSize($event)"/>
    </section>
  `,
  styles: [
    `
    .sessions-table-toolbar {display:flex; justify-content:space-between; flex-wrap:wrap; align-items:center; gap:12px; margin:20px 0}
    .sessions-auto {color:var(--text-muted, #64748b); font-size:.88rem}
    .sessions-table-wrapper {overflow-x:auto}
    table {width:100%; min-width:720px; background:transparent}
    .session-current {display:inline-block; margin-left:10px; padding:3px 9px; border-radius:15px; background:#d1fae5; color:#065f46; font-size:.78rem; font-weight:700}
    .sessions-error {display:flex;align-items:center;gap:12px;color:#b91c1c;margin:12px 0}
    .sessions-hint {padding:25px; text-align:center}
  `,
  ],
})
export class SessionsComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly dialog = inject(MatDialog);
  private readonly notifications = inject(NotificationService);
  private readonly destroyRef = inject(DestroyRef);

  readonly Math = Math;
  readonly columns = ['sesion', 'fechaCreacionUtc', 'expiraUtc', 'action'];
  readonly sessions = signal<readonly UserSession[]>([]);
  readonly total = signal(0);
  readonly page = signal(1);
  readonly pageSize = signal(readPageSize('sessions', 10));
  readonly sortField = signal('fechaCreacionUtc');
  readonly sortDirection = signal<'asc' | 'desc'>('desc');
  readonly pending = signal(false);
  readonly error = signal<string | null>(null);
  readonly initialLoading = signal(true);

  // Una sola tuberia para el listado. switchMap cancela una pagina anterior
  // cuando el usuario cambia pagina u orden, sin tocar las revocaciones.
  private readonly listRequests = new Subject<{ silent: boolean }>();
  private listInFlight = false;
  private lastSilentRequestAt = 0;

  private readonly dateFormat = new Intl.DateTimeFormat('es-CO', {
    timeZone: 'America/Bogota',
    year: 'numeric',
    month: 'short',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
    hour12: true,
  });

  constructor() {
    this.listRequests
      .pipe(
        switchMap(({ silent }) => {
          this.listInFlight = true;
          if (!silent) this.error.set(null);
          return this.auth
            .sessions(this.page(), this.pageSize(), this.sortField(), this.sortDirection())
            .pipe(
              catchError(() => {
                if (!silent) this.error.set('No fue posible consultar las sesiones.');
                return EMPTY;
              }),
              finalize(() => {
                this.listInFlight = false;
                this.initialLoading.set(false);
              }),
            );
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => {
        const actual = this.sessions();
        const nuevos = result.registros;
        const cambiaron =
          actual.length !== nuevos.length ||
          actual.some((sesion, indice) => {
            const otra = nuevos[indice];
            return (
              !otra ||
              sesion.sesionId !== otra.sesionId ||
              sesion.fechaCreacionUtc !== otra.fechaCreacionUtc ||
              sesion.expiraUtc !== otra.expiraUtc
            );
          });
        if (cambiaron) this.sessions.set(nuevos);
        if (this.total() !== result.totalRegistros) this.total.set(result.totalRegistros);
        if (this.error() !== null) this.error.set(null);
      });

    this.load();
    foregroundRefreshEvents()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.load(true));
  }

  formatDate(value: string): string {
    const date = new Date(value);
    return Number.isNaN(date.getTime()) ? 'Fecha no disponible' : this.dateFormat.format(date);
  }

  isCurrent(item: UserSession): boolean {
    const current = this.auth.session.sessionId;
    return current !== null && current.toLowerCase() === item.sesionId.toLowerCase();
  }

  load(silent = false): void {
    if (!this.auth.session.loggedIn()) return;
    if (silent) {
      if (document.visibilityState !== 'visible' || this.pending() || this.listInFlight) return;
      const now = Date.now();
      if (now - this.lastSilentRequestAt < 10_000) return;
      this.lastSilentRequestAt = now;
    }
    // Los cambios manuales NUNCA se bloquean por una consulta en segundo plano.
    // La ultima peticion tiene prioridad y las filas anteriores quedan visibles.
    this.listRequests.next({ silent });
  }

  changePage(page: number): void {
    this.page.set(page);
    this.load();
  }

  changeSize(size: number): void {
    this.pageSize.set(size);
    writePageSize('sessions', size);
    this.changePage(1);
  }

  changeSort(event: Sort): void {
    const field = event.active === 'expiraUtc' ? 'expiraUtc' : 'fechaCreacionUtc';
    this.sortField.set(field);
    this.sortDirection.set(event.direction === 'asc' ? 'asc' : 'desc');
    this.page.set(1);
    this.load();
  }

  private operationResult(success: boolean, description: string): void {
    if (success) this.notifications.success('Operación completada', description);
    else this.notifications.error('No se pudo completar la operación', description);
  }
  revoke(item: UserSession): void {
    if (this.pending()) return;
    const current = this.isCurrent(item);
    const reference = this.dialog.open(SessionConfirmComponent, {
      width: '440px',
      maxWidth: 'calc(100vw - 32px)',
      panelClass: 'orq-confirm-dialog',
      data: {
        title: current ? 'Cerrar esta sesión' : 'Revocar sesión',
        description: current
          ? 'Se cerrará tu sesión actual y volverás al inicio de sesión. ¿Deseas continuar?'
          : 'Este acceso dejará de estar autorizado. El otro navegador será desconectado al comprobar su sesión. ¿Deseas continuar?',
        confirmLabel: current ? 'Cerrar sesión' : 'Revocar acceso',
      } satisfies ConfirmData,
    });
    reference
      .afterClosed()
      .pipe(
        take(1),
        filter((confirmed) => confirmed === true),
        switchMap(() => {
          this.pending.set(true);
          this.error.set(null);
          return this.auth
            .revokeSession(item.sesionId)
            .pipe(finalize(() => this.pending.set(false)));
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          if (current) {
            this.auth.session.clear();
            void this.router.navigateByUrl('/auth/login');
          } else {
            this.load();
            this.operationResult(true, 'Sesión revocada.');
          }
        },
        error: () => this.operationResult(false, 'No fue posible revocar la sesión.'),
      });
  }

  revokeAll(): void {
    if (this.pending()) return;
    const reference = this.dialog.open(SessionConfirmComponent, {
      width: '440px',
      maxWidth: 'calc(100vw - 32px)',
      panelClass: 'orq-confirm-dialog',
      data: {
        title: 'Cerrar todas las sesiones',
        description:
          'Esta acción cerrará todas tus sesiones, incluida la actual. ¿Deseas continuar?',
        confirmLabel: 'Cerrar todas',
      } satisfies ConfirmData,
    });
    reference
      .afterClosed()
      .pipe(
        take(1),
        filter((confirmed) => confirmed === true),
        switchMap(() => {
          this.pending.set(true);
          this.error.set(null);
          return this.auth.logoutAll().pipe(finalize(() => this.pending.set(false)));
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => void this.router.navigateByUrl('/auth/login'),
        error: () => this.operationResult(false, 'No fue posible cerrar todas las sesiones.'),
      });
  }
}
