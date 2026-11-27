import { ChangeDetectionStrategy, Component, effect, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSnackBarModule } from '@angular/material/snack-bar';
import { LoadingStore } from './core/auth/loading.store';
import { NotificationService } from './shared/ui/notification.service';
import { ErrorStore } from './core/auth/error.store';
import { SessionRevocationMonitor } from './core/auth/session-revocation-monitor.service';
import { SessionActivityMonitor } from './core/auth/session-activity-monitor.service';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet, MatProgressBarModule, MatSnackBarModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (loading.loading()) {
      <mat-progress-bar
        class="global-loading-bar"
        mode="indeterminate"
        aria-label="Cargando"
      />
    }
    <router-outlet />
  `,
  styles: [
    `
    :host { display: block; }
    .global-loading-bar {
      position: fixed;
      top: 0;
      left: 0;
      right: 0;
      width: 100%;
      z-index: 1100;
      pointer-events: none;
    }
  `,
  ],
})
export class AppComponent {
  readonly loading = inject(LoadingStore);
  private readonly monitor = inject(SessionRevocationMonitor);
  private readonly activityMonitor = inject(SessionActivityMonitor);
  private readonly errors = inject(ErrorStore);
  private readonly notifications = inject(NotificationService);

  constructor() {
    effect(() => {
      const msg = this.errors.message();
      if (msg) {
        this.notifications.error(msg);
        this.errors.clear();
      }
    });
  }
}
