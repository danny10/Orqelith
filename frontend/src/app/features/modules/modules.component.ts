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
import { catchError, EMPTY, exhaustMap, filter, finalize, merge, of, take, tap } from 'rxjs';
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
  selector: 'app-modules',
  standalone: true,
  imports: [MatButtonModule, MatCardModule, OwnBranchesComponent, StatusPillComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './modules.component.html',
  styleUrl: './modules.component.css',
})
export class ModulesComponent {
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
      this.result.set(null);
      this.refreshing.set(false);
      if (!tokens || !organization || !context || changing || restricted) return;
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
    const change: ModuleAdmissionChange = {
      organizacionId: organization,
      contextoId: context,
      admiteAltas: !latest.admiteAltas,
      version: latest.version,
      motivo: '',
    };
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
        if (typeof reason !== 'string' || !this.sameContext(organization, context, user)) return;
        this.save(latest.codigo, { ...change, motivo: reason.trim() }, user);
      });
  }

  private save(code: string, change: ModuleAdmissionChange, user: string): void {
    const { organizacionId: organization, contextoId: context } = change;
    if (this.saving() || !this.sameContext(organization, context, user)) return;
    const view = this.view();
    if (
      this.refreshing() ||
      view.kind !== 'ready' ||
      !canSubmitAdmission(view.data, code, change)
    ) {
      this.reload();
      this.showResult(
        false,
        'No se aplicó el cambio',
        'La información se está actualizando o cambió. Revisa el estado antes de confirmar nuevamente.',
        organization,
        context,
        user,
      );
      return;
    }
    this.saving.set(true);
    const finish = (success: boolean, description: string) => {
      this.saving.set(false);
      if (!this.sameContext(organization, context, user)) return;
      this.reload();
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
        error: (error: unknown) => finish(false, problemMessage(error)),
      });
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
    this.result.set(null);
    this.retry.update((value) => value + 1);
  }
}
