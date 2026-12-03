import { sameRows } from '../../shared/ui/list-snapshot';
import { IconComponent } from '../../shared/ui/icon.component';
import { foregroundRefreshEvents, SilentRefreshGate } from '../../shared/ui/foreground-refresh';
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
import type { Sort } from '@angular/material/sort';
import { SortHeaderComponent } from '../../shared/ui/sort-header.component';
import { Router } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { EMPTY, Observable, Subject, catchError, filter, finalize, switchMap, take } from 'rxjs';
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
  imports: [MatButtonModule, PaginationComponent, SortHeaderComponent, SkeletonComponent],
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
      <div class="table-wrap sessions-table-wrapper" tabindex="0" role="region" aria-label="Desplazamiento de sesiones de usuario" [attr.aria-busy]="initialLoading()">
        <table class="orq-data-table" aria-label="Sesiones de usuario">
          <thead><tr>
            <th scope="col">Sesión</th>
            <th scope="col" [attr.aria-sort]="sortField() === 'fechaCreacionUtc' ? (sortDirection() === 'asc' ? 'ascending' : 'descending') : null">
              <app-sort-header field="fechaCreacionUtc" label="Creada" [active]="sortField() === 'fechaCreacionUtc'" [direction]="sortDirection()" (sortChange)="sortBy($event)"/>
            </th>
            <th scope="col" [attr.aria-sort]="sortField() === 'expiraUtc' ? (sortDirection() === 'asc' ? 'ascending' : 'descending') : null">
              <app-sort-header field="expiraUtc" label="Vence" [active]="sortField() === 'expiraUtc'" [direction]="sortDirection()" (sortChange)="sortBy($event)"/>
            </th>
            <th scope="col">Acción</th>
          </tr></thead>
          <tbody>
            @for (item of sessions(); track item.sesionId) {
              <tr>
                <td><strong>{{ isCurrent(item) ? 'Sesión de este dispositivo' : 'Otra sesión' }}</strong>
                  @if (isCurrent(item)) { <span class="session-current">Actual</span> }
                </td>
                <td>{{ formatDate(item.fechaCreacionUtc) }}</td>
                <td>{{ formatDate(item.expiraUtc) }}</td>
                <td><button mat-stroked-button type="button" [disabled]="pending()" (click)="revoke(item)">
                  {{ isCurrent(item) ? 'Cerrar esta sesión' : 'Revocar' }}
                </button></td>
              </tr>
            }
          </tbody>
        </table>
        @if (initialLoading() && sessions().length === 0) { <p class="sessions-hint" aria-live="polite">Consultando sesiones…</p> }
        @if (!initialLoading() && sessions().length === 0 && !error()) { <p class="sessions-hint">No hay sesiones activas.</p> }
      </div>
      <app-pagination [page]="page()" [pages]="Math.ceil(total()/pageSize())" [total]="total()"
        [size]="pageSize()" [busy]="initialLoading()" (pageChange)="changePage($event)" (sizeChange)="changeSize($event)"/>
    </section>
  `,
  styleUrl: './sessions.component.css',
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
  private readonly silentRefresh = new SilentRefreshGate();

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
        const cambiaron = !sameRows(
          actual,
          nuevos,
          (session, other) =>
            session.sesionId === other.sesionId &&
            session.fechaCreacionUtc === other.fechaCreacionUtc &&
            session.expiraUtc === other.expiraUtc,
        );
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
      if (
        !this.silentRefresh.tryStart(
          document.visibilityState === 'visible' && !this.pending() && !this.listInFlight,
        )
      )
        return;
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

  sortBy(field: string): void {
    this.changeSort({
      active: field,
      direction: this.sortField() === field && this.sortDirection() === 'asc' ? 'desc' : 'asc',
    });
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
  private confirmOperation(
    data: ConfirmData,
    request: () => Observable<unknown>,
    success: () => void,
    failure: string,
  ): void {
    if (this.pending()) return;
    this.pending.set(true);
    const reference = this.dialog.open(SessionConfirmComponent, {
      width: '440px',
      maxWidth: 'calc(100vw - 32px)',
      panelClass: 'orq-confirm-dialog',
      data,
    });
    reference
      .afterClosed()
      .pipe(
        take(1),
        filter((confirmed) => confirmed === true),
        switchMap(() => {
          this.error.set(null);
          return request();
        }),
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.pending.set(false)),
      )
      .subscribe({ next: success, error: () => this.operationResult(false, failure) });
  }

  revoke(item: UserSession): void {
    const current = this.isCurrent(item);
    this.confirmOperation(
      {
        title: current ? 'Cerrar esta sesión' : 'Revocar sesión',
        description: current
          ? 'Se cerrará tu sesión actual y volverás al inicio de sesión. ¿Deseas continuar?'
          : 'Este acceso dejará de estar autorizado. El otro navegador será desconectado al comprobar su sesión. ¿Deseas continuar?',
        confirmLabel: current ? 'Cerrar sesión' : 'Revocar acceso',
      },
      () => this.auth.revokeSession(item.sesionId),
      () => {
        if (current) {
          this.auth.session.clear();
          void this.router.navigateByUrl('/auth/login');
        } else {
          this.load();
          this.operationResult(true, 'Sesión revocada.');
        }
      },
      'No fue posible revocar la sesión.',
    );
  }

  revokeAll(): void {
    this.confirmOperation(
      {
        title: 'Cerrar todas las sesiones',
        description:
          'Esta acción cerrará todas tus sesiones, incluida la actual. ¿Deseas continuar?',
        confirmLabel: 'Cerrar todas',
      },
      () => this.auth.logoutAll(),
      () => {
        void this.router.navigateByUrl('/auth/login');
      },
      'No fue posible cerrar todas las sesiones.',
    );
  }
}
