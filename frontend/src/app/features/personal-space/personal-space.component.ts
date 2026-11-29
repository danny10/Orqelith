import { IconComponent } from '../../shared/ui/icon.component';
import { MatDialogModule } from '@angular/material/dialog';
import { DraftDialogDirective } from '../../shared/ui/draft-dialog.directive';
import { OperationNoticeComponent } from '../../shared/ui/operation-notice.component';
import { foregroundRefreshEvents } from '../../shared/ui/foreground-refresh';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { EMPTY, finalize, map, of, switchMap } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { SessionStore } from '../../core/auth/session.store';
import { PersonalSpaceApi } from '../../core/api/personal-space.api';
import { MyPersonalSpace, matchesPersonalOwner } from '../../core/api/personal-space.contracts';
import { problemMessage } from '../../core/api/problem-message';
import { ConflictNoticeComponent } from '../../shared/ui/conflict-notice.component';
import { planMerge } from '../../shared/ui/concurrency-merge';
import { isWriteConflict, WriteConflict } from '../../shared/ui/write-conflict';

type Result = { owner: string; sid: string; data: MyPersonalSpace | null; error: string };
type Draft = {
  owner: string;
  sid: string;
  nombre: string;
  version: string | null;
  originalName: string;
  spaceId: string | null;
};

@Component({
  providers: [WriteConflict],
  selector: 'app-personal-space',
  standalone: true,
  imports: [
    IconComponent,
    ConflictNoticeComponent,
    MatDialogModule,
    DraftDialogDirective,
    OperationNoticeComponent,
    FormsModule,
    MatButtonModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './personal-space.component.html',
  styleUrl: './personal-space.component.css',
})
export class PersonalSpaceComponent {
  readonly writeConflict = inject(WriteConflict);
  private readonly session = inject(SessionStore);
  private readonly api = inject(PersonalSpaceApi);
  private readonly destroyRef = inject(DestroyRef);
  private readonly refresh = signal(0);
  private readonly result = signal<Result | null>(null);
  private readonly draft = signal<Draft | null>(null);
  readonly saving = signal(false);
  readonly reviewing = signal(false);
  private readonly notice = signal<{
    owner: string;
    sid: string;
    text: string;
    error: boolean;
  } | null>(null);
  private readonly identity = computed(() => ({
    owner: this.session.tokens()?.userId ?? '',
    sid: this.session.sessionId ?? '',
    changing: this.session.contextChanging(),
  }));
  private matches(owner: string, sid: string): boolean {
    const current = this.identity();
    return !!owner && !!sid && !current.changing && current.owner === owner && current.sid === sid;
  }
  readonly state = computed(() => {
    const r = this.result();
    return r && this.matches(r.owner, r.sid) ? r : null;
  });
  readonly activeDraft = computed(() => {
    const d = this.draft();
    return d && this.matches(d.owner, d.sid) ? d : null;
  });
  readonly activeNotice = computed(() => {
    const n = this.notice();
    return n && this.matches(n.owner, n.sid) ? n : null;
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
      const { owner, sid, changing } = this.identity();
      if (!owner || !sid || changing) return;
      const sub = this.api.get().subscribe({
        next: (data) =>
          this.result.set({
            owner,
            sid,
            data: matchesPersonalOwner(data, owner) ? data : null,
            error: matchesPersonalOwner(data, owner)
              ? ''
              : 'La respuesta no pertenece a tu cuenta.',
          }),
        error: (err: unknown) =>
          this.result.set({ owner, sid, data: null, error: problemMessage(err) }),
      });
      onCleanup(() => sub.unsubscribe());
    });
  }
  reload(): void {
    this.writeConflict.reset();
    this.draft.set(null);
    this.refresh.update((n) => n + 1);
  }
  begin(): void {
    const r = this.state();
    if (!r?.data || this.saving() || this.reviewing() || this.activeDraft()) return;
    this.writeConflict.reset();
    this.notice.set(null);
    this.draft.set({
      owner: r.owner,
      sid: r.sid,
      nombre: r.data.espacio?.nombre ?? 'Mi espacio personal',
      version: r.data.espacio?.version ?? null,
      originalName: r.data.espacio?.nombre ?? 'Mi espacio personal',
      spaceId: r.data.espacio?.id ?? null,
    });
  }
  edit(nombre: string): void {
    if (!this.saving() && !this.reviewing())
      this.draft.update((d) => (d ? { ...d, nombre } : null));
  }
  dismiss(): void {
    this.reload();
  }
  cancel(): void {
    if (!this.saving() && !this.reviewing()) this.dismiss();
  }
  valid(d: Draft): boolean {
    return (
      !this.writeConflict.blocked() &&
      !this.reviewing() &&
      d.nombre.trim().length > 0 &&
      d.nombre.trim().length <= 100
    );
  }
  reviewDifferences(): void {
    const d = this.activeDraft();
    const key = this.writeConflict.contextKey();
    if (
      !d ||
      (d.version !== null && !d.spaceId) ||
      !key ||
      !this.writeConflict.blocked() ||
      this.saving() ||
      this.reviewing()
    )
      return;
    const creating = d.version === null;
    const stillCurrent = () =>
      this.writeConflict.isCurrent(key) && this.activeDraft() === d && this.writeConflict.blocked();
    const reviewError = (text: string) =>
      this.writeConflict.reject(
        text,
        true,
        () => this.reviewDifferences(),
        () => this.dismiss(),
      );
    this.reviewing.set(true);
    this.notice.set(null);
    this.api
      .get()
      .pipe(
        switchMap((data) => {
          if (!stillCurrent()) return EMPTY;
          if (
            !matchesPersonalOwner(data, d.owner) ||
            !data.espacio ||
            !data.espacio.id ||
            (!creating && data.espacio.id !== d.spaceId) ||
            !data.espacio.version
          ) {
            reviewError('No se pudo recuperar el mismo espacio personal. El borrador se conserva.');
            return EMPTY;
          }
          const plan = planMerge<string>([
            {
              key: 'nombre',
              label: 'Nombre del espacio',
              original: [creating ? null : d.originalName.trim()],
              originalDisplay: creating ? 'Espacio personal sin crear' : undefined,
              requireChoice: true,
              draft: [d.nombre.trim()],
              current: [data.espacio.nombre.trim()],
            },
          ]);
          return this.writeConflict.review(plan, true).pipe(map((values) => ({ data, values })));
        }),
        switchMap(({ data, values }) => {
          if (!stillCurrent() || !values || !data.espacio) return EMPTY;
          const nombre = values.get('nombre')?.[0];
          if (typeof nombre !== 'string' || nombre.length === 0 || nombre.length > 100)
            return EMPTY;
          if (nombre === data.espacio.nombre.trim()) return of(data);
          const spaceId = data.espacio.id;
          return this.api.update(nombre, data.espacio.version).pipe(
            map((saved) => {
              if (!matchesPersonalOwner(saved, d.owner) || saved.espacio?.id !== spaceId) {
                throw new Error('La respuesta no pertenece al espacio personal consultado.');
              }
              return saved;
            }),
          );
        }),
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          this.reviewing.set(false);
          this.writeConflict.resumeEditor();
        }),
      )
      .subscribe({
        next: (data) => {
          if (!stillCurrent()) return;
          this.result.set({ owner: d.owner, sid: d.sid, data, error: '' });
          this.notice.set({
            owner: d.owner,
            sid: d.sid,
            text: 'Selección aplicada.',
            error: false,
          });
          this.reload();
        },
        error: (err: unknown) => {
          if (stillCurrent()) reviewError(problemMessage(err));
        },
      });
  }

  save(): void {
    const d = this.activeDraft();
    if (!d || !this.valid(d) || this.saving() || !this.state()?.data) return;
    if ((this.state()?.data?.espacio?.version ?? null) !== d.version) {
      this.writeConflict.reject('El espacio ya no coincide con la versión consultada.', true, () =>
        this.reviewDifferences(),
      );
      return;
    }
    this.saving.set(true);
    this.notice.set(null);
    const request = d.version
      ? this.api.update(d.nombre.trim(), d.version)
      : this.api.create(d.nombre.trim());
    const finish = (text: string, error: boolean) => {
      this.saving.set(false);
      if (!this.matches(d.owner, d.sid)) return;
      this.notice.set({ owner: d.owner, sid: d.sid, text, error });
      this.reload();
    };
    request
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.saving.set(false)),
      )
      .subscribe({
        next: (data) =>
          finish(
            matchesPersonalOwner(data, d.owner)
              ? 'Espacio guardado.'
              : 'La respuesta no pertenece a tu cuenta.',
            !matchesPersonalOwner(data, d.owner),
          ),
        error: (err: unknown) => {
          if (
            d.version === null &&
            this.matches(d.owner, d.sid) &&
            this.activeDraft() === d &&
            isWriteConflict(err)
          ) {
            this.saving.set(false);
            this.writeConflict.reject(
              'Ya tienes un espacio personal. Selecciona el nombre que deseas conservar.',
              true,
              () => this.reviewDifferences(),
            );
            return;
          }
          if (
            this.matches(d.owner, d.sid) &&
            this.writeConflict.report(err, !!this.activeDraft(), undefined, () =>
              this.reviewDifferences(),
            )
          ) {
            this.saving.set(false);
          } else finish(problemMessage(err), true);
        },
      });
  }
}
