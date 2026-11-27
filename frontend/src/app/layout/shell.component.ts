import { workflowAccess } from '../core/api/workflow.contracts';
import { IconComponent } from '../shared/ui/icon.component';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { MatMenuModule } from '@angular/material/menu';
import { MatButtonModule } from '@angular/material/button';
import { timer, switchMap, catchError, EMPTY } from 'rxjs';
import { OrganizationApi } from '../core/api/organization.api';
import { AuthService } from '../core/auth/auth.service';
import { ContextNavigationService } from '../core/auth/context-navigation.service';
import { problemMessage } from '../core/api/problem-message';
import { ThemeStore } from '../core/config/theme.store';
import { formatSessionRoles } from './session-role-label';

@Component({
  selector: 'app-shell',
  standalone: true,
  imports: [
    RouterLink,
    RouterLinkActive,
    RouterOutlet,
    MatButtonModule,
    MatMenuModule,
    IconComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './shell.component.css',
  templateUrl: './shell.component.html',
})
export class ShellComponent {
  readonly auth = inject(AuthService);
  readonly theme = inject(ThemeStore);
  readonly roleLabel = computed(() =>
    this.auth.session.personalAccount()
      ? 'Cuenta personal'
      : !this.auth.session.organizationId() &&
          !this.auth.session.roles().includes('AdministradorGlobal')
        ? 'Pendiente de seleccionar organización'
        : formatSessionRoles(this.auth.session.roles()),
  );
  readonly menuOpen = signal(false);
  private readonly router = inject(Router);
  private readonly context = inject(ContextNavigationService);
  readonly isGlobal = computed(() => this.auth.session.roles().includes('AdministradorGlobal'));
  readonly isAdmin = computed(
    () => this.isGlobal() || this.auth.session.roles().includes('AdministradorEmpresa'),
  );
  readonly canUseWorkflows = computed(() => workflowAccess(this.auth.session.tokens()).access);
  readonly contextError = signal('');
  private readonly orgApi = inject(OrganizationApi);
  readonly organizationCount = signal(0);
  constructor() {
    effect((onCleanup) => {
      const id = this.auth.session.organizationId();
      const global = this.isGlobal();
      this.organizationCount.set(0);
      if (!id || global) return;
      const sub = timer(0, 60_000)
        .pipe(switchMap(() => this.orgApi.mine(1, 10).pipe(catchError(() => EMPTY))))
        .subscribe((r) => this.organizationCount.set(r.totalRegistros));
      onCleanup(() => sub.unsubscribe());
    });
  }
  leave(): void {
    if (this.auth.session.contextChanging()) return;
    this.contextError.set('');
    this.context.change(null).subscribe({
      next: () => void this.router.navigateByUrl('/organizaciones'),
      error: (err) => this.contextError.set(problemMessage(err)),
    });
  }
  logout(): void {
    this.auth.logout().subscribe({
      next: () => {
        void this.router.navigateByUrl('/auth/login');
      },
      error: () => {
        void this.router.navigateByUrl('/auth/login');
      },
    });
  }
}
