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
import { MatButtonModule } from '@angular/material/button';
import { SessionStore } from '../../core/auth/session.store';
import { PersonalSpaceApi } from '../../core/api/personal-space.api';
import { MyPersonalSpace, matchesPersonalOwner } from '../../core/api/personal-space.contracts';
import { problemMessage } from '../../core/api/problem-message';

type Result = { owner: string; sid: string; data: MyPersonalSpace | null; error: string };
type Draft = { owner: string; sid: string; nombre: string; version: string | null };

@Component({
  selector: 'app-personal-space',
  standalone: true,
  imports: [
    IconComponent,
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
  private readonly session = inject(SessionStore);
  private readonly api = inject(PersonalSpaceApi);
  private readonly destroyRef = inject(DestroyRef);
  private readonly refresh = signal(0);
  private readonly result = signal<Result | null>(null);
  private readonly draft = signal<Draft | null>(null);
  readonly saving = signal(false);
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
    this.draft.set(null);
    this.result.set(null);
    this.refresh.update((n) => n + 1);
  }
  begin(): void {
    const r = this.state();
    if (!r?.data || this.saving()) return;
    this.notice.set(null);
    this.draft.set({
      owner: r.owner,
      sid: r.sid,
      nombre: r.data.espacio?.nombre ?? 'Mi espacio personal',
      version: r.data.espacio?.version ?? null,
    });
  }
  edit(nombre: string): void {
    if (!this.saving()) this.draft.update((d) => (d ? { ...d, nombre } : null));
  }
  dismiss(): void {
    this.draft.set(null);
  }
  cancel(): void {
    if (!this.saving()) this.draft.set(null);
  }
  valid(d: Draft): boolean {
    return d.nombre.trim().length > 0 && d.nombre.trim().length <= 100;
  }
  save(): void {
    const d = this.activeDraft();
    if (
      !d ||
      !this.valid(d) ||
      this.saving() ||
      !this.state()?.data ||
      (this.state()?.data?.espacio?.version ?? null) !== d.version
    )
      return;
    this.saving.set(true);
    this.notice.set(null);
    const request = d.version
      ? this.api.update(d.nombre.trim(), d.version)
      : this.api.create(d.nombre.trim());
    const finish = (text: string, error: boolean) => {
      this.saving.set(false);
      if (!this.matches(d.owner, d.sid)) {
        this.draft.set(null);
        this.reload();
        return;
      }
      this.notice.set({ owner: d.owner, sid: d.sid, text, error });
      this.reload();
    };
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (data) =>
        finish(
          matchesPersonalOwner(data, d.owner)
            ? 'Espacio guardado.'
            : 'La respuesta no pertenece a tu cuenta.',
          !matchesPersonalOwner(data, d.owner),
        ),
      error: (err: unknown) => finish(problemMessage(err), true),
    });
  }
}
