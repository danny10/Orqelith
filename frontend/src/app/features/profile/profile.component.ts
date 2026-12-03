import { Roles } from '../../core/auth/roles';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { SkeletonComponent } from '../../shared/ui/skeleton.component';
import { problemMessage } from '../../core/api/problem-message';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { SessionStore } from '../../core/auth/session.store';
import { formatSessionRoles } from '../../layout/session-role-label';
import { ProfileService, UserProfile } from './profile.service';

@Component({
  selector: 'app-profile',
  standalone: true,
  imports: [MatButtonModule, RouterLink, SkeletonComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './profile.component.html',
  styleUrl: './profile.component.css',
})
export class ProfileComponent {
  readonly roleIds = Roles;
  readonly session = inject(SessionStore);
  private readonly service = inject(ProfileService);
  private readonly destroyRef = inject(DestroyRef);
  readonly profile = signal<UserProfile | null>(null);
  readonly pending = signal(false);
  readonly error = signal('');
  readonly accountRoles = computed(() => formatSessionRoles(this.profile()?.roles ?? []));
  readonly effectiveRoles = computed(() =>
    !this.session.organizationId() && !this.session.roles().includes(Roles.globalAdmin)
      ? 'Pendiente de seleccionar organización'
      : formatSessionRoles(this.session.roles()),
  );
  readonly country = (code: string | null | undefined) => {
    if (!code) return '—';
    try {
      return new Intl.DisplayNames(['es'], { type: 'region' }).of(code.toUpperCase()) ?? code;
    } catch {
      return code;
    }
  };
  readonly birth = (date: string | null | undefined) =>
    date && /^\d{4}-\d{2}-\d{2}$/.test(date)
      ? date.split('-').reverse().join('/')
      : date || 'No registrado';
  readonly organizationRole = computed(() => {
    const role = this.session.organizationRole();
    return this.session.organizationId() && role
      ? formatSessionRoles([role])
      : 'Sin organización seleccionada';
  });

  constructor() {
    this.load();
  }

  load(): void {
    if (this.pending()) return;
    this.pending.set(true);
    this.error.set('');
    this.profile.set(null);
    this.service
      .getMe()
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.pending.set(false)),
      )
      .subscribe({
        next: (user) => {
          if (user.id === this.session.tokens()?.userId) this.profile.set(user);
          else this.error.set('No fue posible verificar los datos de la cuenta actual.');
        },
        error: (err: unknown) => {
          this.error.set(
            problemMessage(err, 'No fue posible consultar el perfil. Intenta nuevamente.'),
          );
        },
      });
  }
}
