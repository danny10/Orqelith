import { foregroundRefreshEvents } from '../shared/ui/foreground-refresh';
import { Roles } from '../core/auth/roles';
import { workflowAccess } from '../core/api/workflow.contracts';
import { IconComponent } from '../shared/ui/icon.component';
import {
  afterNextRender,
  Injector,
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  computed,
  effect,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { MatMenuModule } from '@angular/material/menu';
import { MatButtonModule } from '@angular/material/button';
import { merge, of, switchMap, catchError, EMPTY } from 'rxjs';
import { OrganizationApi } from '../core/api/organization.api';
import { AuthService } from '../core/auth/auth.service';
import { ContextNavigationService } from '../core/auth/context-navigation.service';
import { problemMessage } from '../core/api/problem-message';
import { ThemeStore } from '../core/config/theme.store';
import { formatSessionRoles } from './session-role-label';

@Component({
  selector: 'app-shell',
  host: {
    '(keydown.escape)': 'closeMenu($event)',
    '(document:focusin)': 'closeMenuOutside($event)',
    '(document:click)': 'closeMenuOutside($event)',
  },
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
          !this.auth.session.roles().includes(Roles.globalAdmin)
        ? 'Pendiente de seleccionar organización'
        : formatSessionRoles(this.auth.session.roles()),
  );
  readonly menuOpen = signal(false);
  private readonly sidebarElement = viewChild.required<unknown, ElementRef<HTMLElement>>(
    'sidebar',
    { read: ElementRef },
  );
  private readonly menuToggleElement = viewChild.required<unknown, ElementRef<HTMLButtonElement>>(
    'menuToggle',
    { read: ElementRef },
  );
  private readonly router = inject(Router);
  private readonly injector = inject(Injector);
  private routeActivated = false;
  private readonly context = inject(ContextNavigationService);
  readonly isGlobal = computed(() => this.auth.session.roles().includes(Roles.globalAdmin));
  readonly isAdmin = computed(
    () => this.isGlobal() || this.auth.session.roles().includes(Roles.companyAdmin),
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
      const sub = merge(of(undefined), foregroundRefreshEvents())
        .pipe(switchMap(() => this.orgApi.mine(1, 10).pipe(catchError(() => EMPTY))))
        .subscribe((r) => this.organizationCount.set(r.totalRegistros));
      onCleanup(() => sub.unsubscribe());
    });
  }
  skipToContent(event: Event, content: HTMLElement): void {
    event.preventDefault();
    this.menuOpen.set(false);
    content.focus();
  }
  toggleMenu(sidebar: HTMLElement): void {
    if (this.menuOpen()) {
      this.closeMenu();
      return;
    }
    const toggle = this.menuToggleElement().nativeElement;
    this.menuOpen.set(true);
    afterNextRender(
      () => {
        if (this.menuOpen() && sidebar.isConnected && toggle.offsetWidth > 0) {
          sidebar.querySelector<HTMLElement>('a[href]')?.focus();
        }
      },
      { injector: this.injector },
    );
  }
  closeMenu(event?: Event): void {
    if (!this.menuOpen()) return;
    event?.preventDefault();
    this.menuOpen.set(false);
    const toggle = this.menuToggleElement().nativeElement;
    if (toggle.offsetWidth > 0) toggle.focus();
  }
  closeMenuOutside(event: Event): void {
    if (!this.menuOpen()) return;
    const target = event.target;
    if (!(target instanceof Node)) return;
    const toggle = this.menuToggleElement().nativeElement;
    const sidebar = this.sidebarElement().nativeElement;
    if (sidebar.contains(target) || toggle.contains(target)) return;
    // Do not steal focus from the newly focused control.
    this.menuOpen.set(false);
  }
  navigateFromMenu(content: HTMLElement): void {
    if (!this.menuOpen()) return;
    this.menuOpen.set(false);
    content.focus({ preventScroll: true });
  }
  onRouteActivated(content: HTMLElement): void {
    if (!this.routeActivated) {
      this.routeActivated = true;
      return;
    }
    afterNextRender(
      () => {
        if (content.isConnected) content.focus({ preventScroll: true });
      },
      { injector: this.injector },
    );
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
