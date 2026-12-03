import { foregroundRefreshEvents } from '../../shared/ui/foreground-refresh';
import { actionOptions, entityOptions, auditLabel, auditActionLabel } from './audit-presentation';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { AuditDetailDialogComponent } from './audit-detail-dialog.component';
import { BirthDateComponent } from '../../shared/ui/birth-date.component';
import { CatalogSelectComponent } from '../../shared/ui/catalog-select.component';
import { SortHeaderComponent } from '../../shared/ui/sort-header.component';
import { SkeletonComponent } from '../../shared/ui/skeleton.component';
import { PaginationComponent } from '../../shared/ui/pagination.component';
import { readPageSize, writePageSize, validPageSize } from '../../shared/ui/page-preferences';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { DatePipe } from '@angular/common';
import { Subject, switchMap, catchError, EMPTY, finalize } from 'rxjs';
import { Paged } from '../../core/api/contracts';
import { AuditEntry, AuditFilter } from '../../core/api/organization-management.contracts';
import { OrganizationManagementApi } from '../../core/api/organization-management.api';
import { problemMessage } from '../../core/api/problem-message';
export function auditDate(date: string, time: string, end: boolean): string | undefined {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(date) || (time && !/^([01]\d|2[0-3]):[0-5]\d$/.test(time)))
    return undefined;
  const t = time || (end ? '23:59' : '00:00');
  const d = new Date(`${date}T${t}:${end ? '59.999' : '00.000'}`);
  if (
    !Number.isFinite(d.getTime()) ||
    `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}` !==
      date
  )
    return undefined;
  return d.toISOString();
}
export { auditLabel, auditValue, auditChanges } from './audit-presentation';
@Component({
  selector: 'app-organization-audit',
  standalone: true,
  imports: [
    MatDialogModule,
    BirthDateComponent,
    CatalogSelectComponent,
    SortHeaderComponent,
    FormsModule,
    RouterLink,
    MatButtonModule,
    DatePipe,
    SkeletonComponent,
    PaginationComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './organization-audit.component.html',
  styleUrls: ['../../shared/ui/management-form.css', './organization-audit.component.css'],
})
export class OrganizationAuditComponent {
  private readonly api = inject(OrganizationManagementApi);
  private readonly destroy = inject(DestroyRef);
  readonly id = inject(ActivatedRoute).snapshot.paramMap.get('id') ?? '';
  readonly data = signal<Paged<AuditEntry> | null>(null);
  readonly error = signal('');
  readonly loading = signal(false);
  private readonly dialog = inject(MatDialog);
  readonly actions = actionOptions;
  readonly actionLabel = auditActionLabel;
  action = '';
  entity = '';
  actor = '';
  from = '';
  to = '';
  fromTime = '';
  toTime = '';
  readonly entities = entityOptions;
  readonly label = auditLabel;
  sort = 'creadaUtc';
  direction: 'asc' | 'desc' = 'desc';
  openDetail(entry: AuditEntry) {
    const ref = this.dialog.open(AuditDetailDialogComponent, {
      data: entry,
      width: '760px',
      maxWidth: 'calc(100vw - 32px)',
      panelClass: 'orq-confirm-dialog',
    });
    this.destroy.onDestroy(() => ref.close());
  }
  private criteria: AuditFilter = {};
  private readonly requests = new Subject<number>();
  constructor() {
    this.requests
      .pipe(
        switchMap((p) => {
          this.loading.set(true);
          return this.api.audit(this.id, p, this.criteria, this.pageSize).pipe(
            catchError((err) => {
              this.error.set(problemMessage(err));
              return EMPTY;
            }),
            finalize(() => this.loading.set(false)),
          );
        }),
        takeUntilDestroyed(this.destroy),
      )
      .subscribe((r) => this.data.set(r));
    this.page(1);
    foregroundRefreshEvents()
      .pipe(takeUntilDestroyed(this.destroy))
      .subscribe(() => {
        if (!this.loading() && document.visibilityState === 'visible')
          this.requests.next(this.data()?.pagina ?? 1);
      });
  }
  sortBy(field: string): void {
    this.direction = this.sort === field && this.direction === 'asc' ? 'desc' : 'asc';
    this.sort = field;
    this.apply();
  }
  reset(): void {
    this.action = this.entity = this.actor = this.from = this.to = this.fromTime = this.toTime = '';
    this.sort = 'creadaUtc';
    this.direction = 'desc';
    this.apply();
  }
  pageSize = readPageSize('audit');
  resize(size: number): void {
    if (!validPageSize(size)) return;
    this.pageSize = size;
    writePageSize('audit', size);
    this.page(1);
  }
  page(p: number): void {
    this.error.set('');
    this.requests.next(p);
  }
  apply(): void {
    const from = auditDate(this.from, this.fromTime, false),
      to = auditDate(this.to, this.toTime, true);
    if (
      (this.from && !from) ||
      (this.to && !to) ||
      (!this.from && this.fromTime) ||
      (!this.to && this.toTime)
    ) {
      this.error.set('Indica fechas y horas válidas.');
      return;
    }
    if (from && to && from > to) {
      this.error.set('El rango de fechas es inválido.');
      return;
    }
    this.criteria = {
      ordenCampo: this.sort,
      ordenDireccion: this.direction,
      accion: this.action.trim(),
      entidad: this.entity,
      actorNombre: this.actor.trim() || undefined,
      desdeUtc: from,
      hastaUtc: to,
    };
    this.page(1);
  }
}
