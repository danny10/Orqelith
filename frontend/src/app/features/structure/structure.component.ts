import { IconComponent } from '../../shared/ui/icon.component';
import { CatalogSelectComponent } from '../../shared/ui/catalog-select.component';
import { PaginationComponent } from '../../shared/ui/pagination.component';
import { readPageSize, validPageSize, writePageSize } from '../../shared/ui/page-preferences';
import { StatusPillComponent } from '../../shared/ui/status-pill.component';
import { workflowAccess } from '../../core/api/workflow.contracts';
import { MatDialogModule } from '@angular/material/dialog';
import { DraftDialogDirective } from '../../shared/ui/draft-dialog.directive';
import { OperationNoticeComponent } from '../../shared/ui/operation-notice.component';
import { foregroundRefreshEvents } from '../../shared/ui/foreground-refresh';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { EMPTY, finalize, map, Observable, switchMap } from 'rxjs';
import { ConflictNoticeComponent } from '../../shared/ui/conflict-notice.component';
import { planMerge } from '../../shared/ui/concurrency-merge';
import { SessionStore } from '../../core/auth/session.store';
import { AuthTokens } from '../../core/api/contracts';
import { StructureApi } from '../../core/api/structure.api';
import { matchesUnitContext, Unit, UnitsPage, UnitType } from '../../core/api/structure.contracts';
import { problemMessage } from '../../core/api/problem-message';
import { WriteConflict } from '../../shared/ui/write-conflict';

type Draft = {
  ownerKey: string;
  originalName: string;
  originalActive: boolean;
  org: string;
  ctx: string;
  tipo: UnitType;
  id: string | null;
  version: string | null;
  codigo: string;
  nombre: string;
  activa: boolean;
  motivo: string;
};
type State = { kind: 'ready'; data: UnitsPage } | { kind: 'error'; error: string };
@Component({
  providers: [WriteConflict],
  selector: 'app-structure',
  standalone: true,
  imports: [
    IconComponent,
    CatalogSelectComponent,
    PaginationComponent,
    StatusPillComponent,
    MatDialogModule,
    DraftDialogDirective,
    OperationNoticeComponent,
    ConflictNoticeComponent,
    RouterLink,
    FormsModule,
    MatButtonModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './structure.component.html',
  styleUrl: './structure.component.css',
})
export class StructureComponent {
  readonly writeConflict = inject(WriteConflict);
  private readonly session = inject(SessionStore);
  readonly canManage = computed(() => workflowAccess(this.session.tokens()).admin);
  private readonly api = inject(StructureApi);
  private readonly destroyRef = inject(DestroyRef);
  readonly types: readonly { value: UnitType; label: string }[] = [
    { value: 'sucursal', label: 'Sucursales' },
    { value: 'departamento', label: 'Departamentos' },
    { value: 'centro-costo', label: 'Centros de costos' },
  ];
  readonly type = signal<UnitType>('sucursal');
  readonly page = signal(1);
  readonly pageSize = signal(readPageSize('structure'));
  resize(size: number): void {
    if (!validPageSize(size) || this.saving() || this.activeDraft()) return;
    writePageSize('structure', size);
    this.page.set(1);
    this.pageSize.set(size);
  }
  goPage(page: number): void {
    if (page >= 1 && page <= 10000 && !this.saving() && !this.activeDraft()) this.page.set(page);
  }
  dismiss(): void {
    this.writeConflict.reset();
    this.draft.set(null);
    this.refresh.update((n) => n + 1);
  }
  private readonly refresh = signal(0);
  private readonly result = signal<{
    org: string;
    ctx: string;
    tokens: AuthTokens;
    tipo: UnitType;
    page: number;
    size: number;
    state: State;
  } | null>(null);
  private readonly draft = signal<Draft | null>(null);
  readonly saving = signal(false);
  readonly reviewing = signal(false);
  readonly reviewError = signal('');
  private readonly message = signal<{
    org: string;
    ctx: string;
    error: boolean;
    text: string;
  } | null>(null);
  readonly state = computed(() => {
    const r = this.result();
    return r &&
      !this.session.contextChanging() &&
      r.org === this.session.organizationId() &&
      r.ctx === this.session.contextId() &&
      r.tokens === this.session.tokens() &&
      r.tipo === this.type() &&
      r.page === this.page() &&
      r.size === this.pageSize()
      ? r.state
      : null;
  });
  readonly canCreate = computed(() => this.canManage() && this.state()?.kind === 'ready');
  readonly activeDraft = computed(() => {
    const d = this.draft();
    return d &&
      this.canManage() &&
      this.writeConflict.isCurrent(d.ownerKey) &&
      !this.session.contextChanging() &&
      d.org === this.session.organizationId() &&
      d.ctx === this.session.contextId() &&
      d.tipo === this.type()
      ? d
      : null;
  });
  readonly activeMessage = computed(() => {
    const m = this.message();
    return m &&
      !this.session.contextChanging() &&
      m.org === this.session.organizationId() &&
      m.ctx === this.session.contextId()
      ? m
      : null;
  });
  constructor() {
    effect(() => {
      const d = this.draft();
      if (d && !this.activeDraft()) this.draft.set(null);
    });
    foregroundRefreshEvents()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        if (!this.saving() && !this.activeDraft()) this.refresh.update((n) => n + 1);
      });

    effect((onCleanup) => {
      this.refresh();
      const org = this.session.organizationId(),
        ctx = this.session.contextId(),
        tokens = this.session.tokens();
      const tipo = this.type(),
        page = this.page(),
        size = this.pageSize(),
        changing = this.session.contextChanging();
      if (!org || !ctx || !tokens || changing || !this.canManage()) return;
      const set = (state: State) => this.result.set({ org, ctx, tokens, tipo, page, size, state });
      const subscription = this.api.list(tipo, page, size).subscribe({
        next: (data) =>
          set(
            matchesUnitContext(data, org, ctx) &&
              data.pagina === page &&
              data.unidades.every((u) => u.tipo === tipo)
              ? { kind: 'ready', data }
              : { kind: 'error', error: 'La respuesta no coincide con el contexto actual.' },
          ),
        error: (err: unknown) => set({ kind: 'error', error: problemMessage(err) }),
      });
      onCleanup(() => subscription.unsubscribe());
    });
  }
  selectType(value: string): void {
    if (value === 'sucursal' || value === 'departamento' || value === 'centro-costo')
      this.select(value);
  }
  select(type: UnitType): void {
    if (this.saving()) return;
    this.draft.set(null);
    this.message.set(null);
    this.page.set(1);
    this.type.set(type);
  }
  previousPage(): void {
    if (this.page() > 1) this.page.update((n) => n - 1);
  }
  nextPage(): void {
    if (this.page() < 10000) this.page.update((n) => n + 1);
  }
  reload(): void {
    this.refresh.update((n) => n + 1);
  }
  begin(unit?: Unit): void {
    const org = this.session.organizationId(),
      ctx = this.session.contextId();
    const state = this.state();
    const ownerKey = this.writeConflict.contextKey();
    if (
      !ownerKey ||
      !org ||
      !ctx ||
      !this.canManage() ||
      this.session.contextChanging() ||
      this.saving() ||
      this.activeDraft() ||
      state?.kind !== 'ready'
    )
      return;
    if (unit) {
      const latest = state.data.unidades.find((entry) => entry.id === unit?.id);
      if (!latest?.version) {
        this.reload();
        return;
      }
      unit = latest;
    }
    this.writeConflict.reset();
    this.message.set(null);
    this.reviewError.set('');
    this.draft.set({
      ownerKey,
      originalName: unit?.nombre ?? '',
      originalActive: unit?.activa ?? true,
      org,
      ctx,
      tipo: this.type(),
      id: unit?.id ?? null,
      version: unit?.version ?? null,
      codigo: unit?.codigo ?? '',
      nombre: unit?.nombre ?? '',
      activa: unit?.activa ?? true,
      motivo: '',
    });
  }
  edit(field: 'codigo' | 'nombre' | 'motivo', value: string): void {
    if (!this.saving() && !this.reviewing())
      this.draft.update((d) => (d ? { ...d, [field]: value } : null));
  }
  setActive(activa: boolean): void {
    if (!this.saving() && !this.reviewing())
      this.draft.update((d) => (d ? { ...d, activa } : null));
  }
  cancel(): void {
    if (!this.saving() && !this.reviewing()) this.dismiss();
  }
  valid(d: Draft): boolean {
    return (
      !this.writeConflict.blocked() &&
      !this.reviewing() &&
      (!!d.id || /^[A-Za-z0-9][A-Za-z0-9_-]{0,39}$/.test(d.codigo.trim())) &&
      d.nombre.trim().length > 0 &&
      d.nombre.length <= 180 &&
      d.motivo.trim().length >= 5 &&
      d.motivo.length <= 500
    );
  }
  reviewDifferences(): void {
    const d = this.activeDraft();
    if (!d?.id || !d.version || !this.writeConflict.blocked() || this.saving() || this.reviewing())
      return;
    const page = this.page(),
      size = this.pageSize();
    const stillCurrent = () =>
      this.activeDraft() === d &&
      this.writeConflict.blocked() &&
      this.page() === page &&
      this.pageSize() === size;
    this.reviewError.set('');
    this.reviewing.set(true);
    this.api
      .list(d.tipo, page, size)
      .pipe(
        switchMap((data) => {
          if (!stillCurrent()) return EMPTY;
          const unit = data.unidades.find((entry) => entry.id === d.id);
          if (
            !matchesUnitContext(data, d.org, d.ctx) ||
            data.pagina !== page ||
            !unit ||
            unit.tipo !== d.tipo ||
            unit.codigo !== d.codigo ||
            !unit.version
          ) {
            this.reviewError.set('No se pudo recuperar la misma unidad. El borrador se conserva.');
            return EMPTY;
          }
          const plan = planMerge<string>([
            {
              key: 'name',
              label: 'Nombre',
              original: [d.originalName.trim()],
              draft: [d.nombre.trim()],
              current: [unit.nombre.trim()],
            },
            {
              key: 'active',
              label: 'Estado de la unidad',
              original: [d.originalActive ? 'Activa' : 'Inactiva'],
              draft: [d.activa ? 'Activa' : 'Inactiva'],
              current: [unit.activa ? 'Activa' : 'Inactiva'],
              requireChoice: d.activa !== d.originalActive,
            },
          ]);
          return this.writeConflict.review(plan).pipe(map((values) => ({ data, unit, values })));
        }),
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          this.reviewing.set(false);
          this.writeConflict.resumeEditor();
        }),
      )
      .subscribe({
        next: ({ data, unit, values }) => {
          if (!stillCurrent() || !values) return;
          const nombre = values.get('name')?.[0],
            activa = values.get('active')?.[0];
          const tokens = this.session.tokens();
          if (
            typeof nombre !== 'string' ||
            (activa !== 'Activa' && activa !== 'Inactiva') ||
            !tokens
          )
            return;
          this.result.set({
            org: d.org,
            ctx: d.ctx,
            tokens,
            tipo: d.tipo,
            page,
            size,
            state: { kind: 'ready', data },
          });
          this.draft.set({
            ...d,
            nombre,
            activa: activa === 'Activa',
            originalName: unit.nombre,
            originalActive: unit.activa,
            version: unit.version,
          });
          this.writeConflict.reset();
        },
        error: (err: unknown) => {
          if (stillCurrent()) this.reviewError.set(problemMessage(err));
        },
      });
  }
  save(): void {
    const d = this.activeDraft();
    if (!d || this.saving() || !this.valid(d) || !this.canCreate()) return;
    const current = this.state();
    if (d.id && current?.kind !== 'ready') return;
    if (
      d.id &&
      current?.kind === 'ready' &&
      !current.data.unidades.some((u) => u.id === d.id && u.version === d.version)
    ) {
      this.writeConflict.reject('La unidad ya no coincide con la versión consultada.', true, () =>
        this.reviewDifferences(),
      );
      return;
    }
    const common = {
      organizacionId: d.org,
      contextoId: d.ctx,
      nombre: d.nombre.trim(),
      motivo: d.motivo.trim(),
    };
    const request: Observable<Unit> =
      d.id && d.version
        ? this.api.update(d.id, { ...common, version: d.version, activa: d.activa })
        : this.api.create({ ...common, tipo: d.tipo, codigo: d.codigo.trim() });
    this.saving.set(true);
    this.message.set(null);
    const finish = (text: string, error: boolean) => {
      this.saving.set(false);
      if (
        !this.writeConflict.isCurrent(d.ownerKey) ||
        this.session.contextChanging() ||
        d.org !== this.session.organizationId() ||
        d.ctx !== this.session.contextId()
      )
        return;
      this.draft.set(null);
      this.message.set({ org: d.org, ctx: d.ctx, error, text });
      this.reload();
    };
    request
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.saving.set(false)),
      )
      .subscribe({
        next: () => finish('Unidad guardada.', false),
        error: (err: unknown) => {
          const same =
            this.writeConflict.isCurrent(d.ownerKey) &&
            !this.session.contextChanging() &&
            d.org === this.session.organizationId() &&
            d.ctx === this.session.contextId();
          if (
            same &&
            this.writeConflict.report(
              err,
              !!this.activeDraft(),
              undefined,
              d.id ? () => this.reviewDifferences() : undefined,
            )
          ) {
            this.saving.set(false);
            if (!d.id) this.refresh.update((n) => n + 1);
          } else finish(problemMessage(err), true);
        },
      });
  }
}
