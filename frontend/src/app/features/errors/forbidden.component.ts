import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
@Component({
  selector: 'app-forbidden',
  standalone: true,
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<main class="auth-page"><section class="error-page"><h1>403</h1><p>No tienes permiso para acceder a esta sección.</p><a routerLink="/organizaciones">Volver a organizaciones</a></section></main>`,
})
export class ForbiddenComponent {}
