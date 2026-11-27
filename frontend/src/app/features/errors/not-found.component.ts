import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
@Component({
  selector: 'app-not-found',
  standalone: true,
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<main class="auth-page"><section class="error-page"><h1>404</h1><p>La página solicitada no existe.</p><a routerLink="/">Volver al inicio</a></section></main>`,
})
export class NotFoundComponent {}
