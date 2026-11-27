import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
@Component({
  selector: 'app-recovery',
  standalone: true,
  imports: [RouterLink, MatButtonModule, MatCardModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
<main class="auth-page"><mat-card class="auth-card"><mat-card-header><mat-card-title>Recuperación de contraseña</mat-card-title></mat-card-header>
<mat-card-content><p>La recuperación por correo electrónico todavía no está disponible. Contacta al administrador por un canal autorizado.</p><a mat-stroked-button routerLink="/auth/login">Regresar al login</a></mat-card-content></mat-card></main>`,
})
export class RecoveryComponent {}
