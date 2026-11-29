import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  inject,
  signal,
  untracked,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog, MatDialogRef } from '@angular/material/dialog';
import {
  catchError,
  EMPTY,
  exhaustMap,
  filter,
  finalize,
  map,
  merge,
  of,
  switchMap,
  take,
  tap,
} from 'rxjs';
import { SessionStore } from '../../core/auth/session.store';
import { ModuleCatalogApi } from '../../core/api/module-catalog.api';
import {
  canConfigureAdmission,
  canSubmitAdmission,
  matchesModuleContext,
  ModuleAdmissionChange,
  ModuleContext,
  ModuleEntry,
  moduleAccessLabel,
  moduleActionLabel,
} from '../../core/api/module-catalog.contracts';
import { problemMessage } from '../../core/api/problem-message';
import { isWriteConflict, WriteConflict } from '../../shared/ui/write-conflict';
import { stateIntentPlan } from '../../shared/ui/state-intent-review';
import { AuthTokens } from '../../core/api/contracts';
import {
  ConfirmReasonComponent,
  ConfirmReasonData,
} from '../../shared/ui/confirm-reason.component';
import { NotificationService } from '../../shared/ui/notification.service';
import { StatusPillComponent } from '../../shared/ui/status-pill.component';
import { foregroundRefreshEvents } from '../../shared/ui/foreground-refresh';
import { OwnBranchesComponent } from './own-branches.component';

type ModuleView =
  { kind: 'loading' } | { kind: 'error'; message: string } | { kind: 'ready'; data: ModuleContext };

@Component({
  providers: [WriteConflict],
  selector: 'app-modules',
  standalone: true,
  imports: [MatButtonModule, MatCardModule, OwnBranchesComponent, StatusPillComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './modules.component.html',
  styleUrl: './modules.component.css',
})
export class ModulesComponent {
  readonly writeConflict = inject(WriteConflict);
  private readonly session = inject(SessionStore);
  private readonly api = inject(ModuleCatalogApi);
  private readonly dialog = inject(MatDialog);
  private readonly destroyRef = inject(DestroyRef);
  private readonly retry = signal(0);
  private readonly result = signal<{
    tokens: AuthTokens;
    organization: string;
    context: string;
    view: ModuleView;
  } | null>(null);
  private confirmation: MatDialogRef<ConfirmReasonComponent, string | null> | null = null;
  private readonly notifications = inject(NotificationService);
  private readonly rejected = signal<{
    code: string;
    change: ModuleAdmissionChange;
    user: string;
    key: string;
  } | null>(null);
  readonly conflictDraft = computed(() => {
    const d = this.rejected();
    return d &&
      this.writeConflict.isCurrent(d.key) &&
      this.sameContext(d.change.organizacionId, d.change.contextoId, d.user)
      ? d
      : null;
  });
  readonly reviewing = signal(false);
  readonly reviewError = signal('');
  readonly saving = signal(false);
  readonly confirming = signal(false);
  readonly refreshing = signal(false);
  readonly accessLabel = moduleAccessLabel;
  private dependencyLabel(code: string): string {
    const state = this.view();
    if (state.kind === 'ready') {
      const name = state.data.modulos.find((module) => module.codigo === code)?.nombre;
      if (name) return name;
    }
    return code === 'clientes' ? 'Clientes' : code === 'cobros' ? 'Cobros' : code;
  }
  dependencyLabels(module: ModuleEntry): string {
    return module.dependencias.map((code) => this.dependencyLabel(code)).join(', ');
  }
  readonly actionLabel = moduleActionLabel;
  readonly canConfigure = canConfigureAdmission;
  readonly view = computed<ModuleView>(() => {
    const result = this.result();
    return !this.session.contextChanging() &&
      !this.session.passwordChangeRequired() &&
      result &&
      result.tokens === this.session.tokens() &&
      result.organization === this.session.organizationId() &&
      result.context === this.session.contextId()
      ? result.view
      : { kind: 'loading' };
  });

  constructor() {
    effect((onCleanup) => {
      this.retry();
      const tokens = this.session.tokens(),
        organization = this.session.organizationId(),
        context = this.session.contextId();
      const changing = this.session.contextChanging(),
        restricted = this.session.passwordChangeRequired();
      this.refreshing.set(false);
      if (!tokens || !organization || !context || changing || restricted) {
        this.result.set(null);
        return;
      }
      const setView = (view: ModuleView) => {
        if (
          this.session.tokens() === tokens &&
          this.sameContext(organization, context, tokens.userId)
        )
          this.result.set({ tokens, organization, context, view });
      };
      let lastRequest = 0;
      const subscription = untracked(() =>
        merge(
          of(true),
          foregroundRefreshEvents().pipe(
            filter(
              () =>
                !this.saving() &&
                !this.confirming() &&
                !this.conflictDraft() &&
                this.session.tokens() === tokens &&
                this.sameContext(organization, context, tokens.userId) &&
                Date.now() - lastRequest >= 10_000,
            ),
          ),
        )
          .pipe(
            exhaustMap(() => {
              lastRequest = Date.now();
              this.refreshing.set(true);
              return this.api.current().pipe(
                tap((data) =>
                  setView(
                    matchesModuleContext(data, organization, context)
                      ? { kind: 'ready', data }
                      : {
                          kind: 'error',
                          message: 'La respuesta no coincide con la organización actual.',
                        },
                  ),
                ),
                catchError((error: unknown) => {
                  setView({ kind: 'error', message: problemMessage(error) });
                  return EMPTY;
                }),
                finalize(() => this.refreshing.set(false)),
              );
            }),
          )
          .subscribe(),
      );
      onCleanup(() => subscription.unsubscribe());
    });
    effect(() => {
      const rejected = this.rejected();
      if (rejected && !this.conflictDraft()) {
        this.rejected.set(null);
        this.reviewError.set('');
        this.writeConflict.reset();
      }
    });
    // Context switch, logout or forced password change closes only dialogs owned by this page.
    effect(() => {
      const organization = this.session.organizationId(),
        context = this.session.contextId();
      const user = this.session.tokens()?.userId;
      const changing = this.session.contextChanging(),
        restricted = this.session.passwordChangeRequired();
      untracked(() => {
        if (
          this.dialogContext &&
          (changing ||
            restricted ||
            !user ||
            organization !== this.dialogContext.organization ||
            context !== this.dialogContext.context ||
            user !== this.dialogContext.user)
        )
          this.closeDialogs();
      });
    });
    this.destroyRef.onDestroy(() => this.closeDialogs());
  }

  private dialogContext: { organization: string; context: string; user: string } | null = null;

  private sameContext(organization: string, context: string, user: string): boolean {
    return (
      !this.session.contextChanging() &&
      !this.session.passwordChangeRequired() &&
      this.session.organizationId() === organization &&
      this.session.contextId() === context &&
      this.session.tokens()?.userId === user
    );
  }

  private closeDialogs(): void {
    this.confirmation?.close(null);
    this.dialogContext = null;
  }

  begin(module: ModuleEntry): void {
    const view = this.view(),
      organization = this.session.organizationId(),
      context = this.session.contextId();
    const user = this.session.tokens()?.userId;
    if (
      this.saving() ||
      this.conflictDraft() ||
      this.confirming() ||
      this.refreshing() ||
      view.kind !== 'ready' ||
      !organization ||
      !context ||
      !user ||
      !this.sameContext(organization, context, user)
    )
      return;
    const latest = view.data.modulos.find((entry) => entry.codigo === module.codigo);
    if (
      !latest ||
      !canConfigureAdmission(view.data, latest) ||
      latest.version !== module.version ||
      latest.admiteAltas !== module.admiteAltas
    )
      return;
    const key = this.writeConflict.contextKey();
    if (!key) return;
    const change: ModuleAdmissionChange = {
      organizacionId: organization,
      contextoId: context,
      admiteAltas: !latest.admiteAltas,
      version: latest.version,
      motivo: '',
    };
    this.confirmAdmission(latest, change, user, key);
  }

  private confirmAdmission(
    latest: ModuleEntry,
    change: ModuleAdmissionChange,
    user: string,
    key: string,
  ): void {
    const { organizacionId: organization, contextoId: context } = change;
    const action = change.admiteAltas ? 'Reanudar' : 'Pausar';
    this.confirming.set(true);
    this.dialogContext = { organization, context, user };
    const ref = this.dialog.open<ConfirmReasonComponent, ConfirmReasonData, string | null>(
      ConfirmReasonComponent,
      {
        width: '550px',
        maxWidth: '95vw',
        panelClass: 'orq-confirm-dialog',
        data: {
          title: `${action} nuevas altas`,
          confirmLabel: action,
          danger: !change.admiteAltas,
          minTrimmedLength: 5,
          initialReason: change.motivo,
          description: change.admiteAltas
            ? `Se habilitarán las nuevas altas de ${latest.nombre}, según los permisos vigentes.`
            : `Se pausarán las nuevas altas de ${latest.nombre}. Las operaciones sobre registros existentes conservarán sus permisos.`,
          items: ['El cambio se aplica únicamente a la organización actual y queda auditado.'],
        },
      },
    );
    this.confirmation = ref;
    ref
      .afterClosed()
      .pipe(take(1), takeUntilDestroyed(this.destroyRef))
      .subscribe((reason) => {
        this.confirmation = null;
        this.confirming.set(false);
        if (!this.writeConflict.isCurrent(key) || !this.sameContext(organization, context, user))
          return;
        if (typeof reason !== 'string') {
          this.discardConflict();
          return;
        }
        this.save(latest.codigo, { ...change, motivo: reason.trim() }, user);
      });
  }

  private save(code: string, change: ModuleAdmissionChange, user: string): void {
    const { organizacionId: organization, contextoId: context } = change;
    const key = this.writeConflict.contextKey();
    if (!key || this.saving() || !this.sameContext(organization, context, user)) return;
    const view = this.view();
    if (
      this.refreshing() ||
      view.kind !== 'ready' ||
      !canSubmitAdmission(view.data, code, change)
    ) {
      this.keepConflict(code, change, user);
      return;
    }
    this.saving.set(true);
    const finish = (success: boolean, description: string) => {
      this.saving.set(false);
      if (!this.writeConflict.isCurrent(key) || !this.sameContext(organization, context, user))
        return;
      if (success) this.discardConflict();
      else this.reload();
      this.showResult(
        success,
        success ? 'Configuración actualizada' : 'No se pudo completar la operación',
        description,
        organization,
        context,
        user,
      );
    };
    this.api
      .setAdmission(code, change)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () =>
          finish(
            true,
            change.admiteAltas
              ? 'Las nuevas altas fueron reanudadas.'
              : 'Las nuevas altas fueron pausadas.',
          ),
        error: (error: unknown) => {
          if (
            this.writeConflict.isCurrent(key) &&
            this.sameContext(organization, context, user) &&
            isWriteConflict(error)
          ) {
            this.saving.set(false);
            this.keepConflict(code, change, user);
          } else finish(false, problemMessage(error));
        },
      });
  }

  private keepConflict(code: string, change: ModuleAdmissionChange, user: string): void {
    const key = this.writeConflict.contextKey();
    if (!key || !this.sameContext(change.organizacionId, change.contextoId, user)) return;
    this.rejected.set({ code, change: { ...change }, user, key });
    this.reviewError.set('');
    this.writeConflict.prepare(() => this.reviewDifferences());
  }

  discardConflict(refresh = true): void {
    if (this.saving() || this.reviewing()) return;
    this.rejected.set(null);
    this.reviewError.set('');
    this.writeConflict.reset();
    if (refresh) this.reload();
  }

  reviewDifferences(): void {
    const d = this.conflictDraft();
    if (!d || !this.writeConflict.blocked() || this.saving() || this.reviewing()) return;
    const stillCurrent = () => this.conflictDraft() === d && this.writeConflict.isCurrent(d.key);
    const finishReview = (title: string, description: string, success: boolean) => {
      this.reviewing.set(false);
      this.discardConflict(false);
      this.writeConflict.inform(title, description, success, () => this.reload());
    };
    this.reviewing.set(true);
    this.reviewError.set('');
    this.api
      .current()
      .pipe(
        switchMap((data) => {
          if (!stillCurrent()) return EMPTY;
          const latest = matchesModuleContext(data, d.change.organizacionId, d.change.contextoId)
            ? data.modulos.find((module) => module.codigo === d.code)
            : undefined;
          if (!latest || !canConfigureAdmission(data, latest)) {
            finishReview(
              'No se puede continuar',
              'El módulo ya no está disponible para esta operación.',
              false,
            );
            return EMPTY;
          }
          const plan = stateIntentPlan(
            `Admisión: ${latest.nombre}`,
            !d.change.admiteAltas,
            latest.admiteAltas,
            'Altas habilitadas',
            'Altas pausadas',
          );
          if (!plan) {
            finishReview(
              'Operación ya realizada',
              'El módulo ya tiene el estado solicitado. No se enviará otra operación.',
              true,
            );
            return EMPTY;
          }
          return this.writeConflict.review(plan).pipe(map((values) => ({ data, latest, values })));
        }),
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.reviewing.set(false)),
      )
      .subscribe({
        next: ({ data, latest, values }) => {
          if (!stillCurrent()) return;
          if (!values) {
            this.reviewing.set(false);
            this.discardConflict();
            return;
          }
          if (
            values.get('state')?.[0] !==
            (d.change.admiteAltas ? 'Altas habilitadas' : 'Altas pausadas')
          ) {
            this.reviewing.set(false);
            this.discardConflict();
            return;
          }
          const tokens = this.session.tokens();
          if (!tokens) return;
          this.result.set({
            tokens,
            organization: d.change.organizacionId,
            context: d.change.contextoId,
            view: { kind: 'ready', data },
          });
          this.rejected.set({ ...d, change: { ...d.change, version: latest.version } });
          this.writeConflict.reset();
          this.reviewing.set(false);
          this.confirmReviewed();
        },
        error: (error: unknown) => {
          if (stillCurrent()) {
            this.reviewing.set(false);
            this.writeConflict.reject(
              problemMessage(error),
              true,
              () => this.reviewDifferences(),
              () => this.discardConflict(),
            );
          }
        },
      });
  }

  confirmReviewed(): void {
    const d = this.conflictDraft();
    if (!d || this.writeConflict.blocked() || this.reviewing() || this.saving()) return;
    const view = this.view();
    const latest =
      view.kind === 'ready'
        ? view.data.modulos.find((entry) => entry.codigo === d.code)
        : undefined;
    if (!latest || view.kind !== 'ready' || !canSubmitAdmission(view.data, d.code, d.change)) {
      this.discardConflict();
      this.writeConflict.inform(
        'No se puede continuar',
        'La configuración volvió a cambiar. Consulta los datos actuales.',
        false,
      );
      return;
    }
    this.confirmAdmission(latest, d.change, d.user, d.key);
  }

  private showResult(
    success: boolean,
    title: string,
    description: string,
    organization: string,
    context: string,
    user: string,
  ): void {
    if (!this.sameContext(organization, context, user)) return;
    if (success) this.notifications.success(title, description);
    else this.notifications.error(title, description);
  }

  reload(): void {
    this.retry.update((value) => value + 1);
  }
}
