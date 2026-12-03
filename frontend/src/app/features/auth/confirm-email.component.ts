import { NotificationService } from '../../shared/ui/notification.service';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { finalize } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AuthService } from '../../core/auth/auth.service';
@Component({
  selector: 'app-confirm-email',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, MatButtonModule, MatCardModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
<main class="auth-page"><mat-card class="auth-card"><mat-card-header><mat-card-title>Confirmar correo</mat-card-title></mat-card-header><mat-card-content><p>Introduce los datos recibidos en el correo de verificación.</p><form [formGroup]="form" (ngSubmit)="submit()" class="column-form">
<label class="orq-field">ID de usuario<input formControlName="usuarioId" required/></label>
<label class="orq-field">Token de confirmación<textarea formControlName="token" required rows="3"></textarea></label>

<button mat-flat-button type="submit" [disabled]="pending()">Confirmar correo</button><a routerLink="/auth/login">Regresar al login</a></form></mat-card-content></mat-card></main>`,
})
export class ConfirmEmailComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(FormBuilder).nonNullable;
  private readonly auth = inject(AuthService);
  private readonly notifications = inject(NotificationService);
  readonly pending = signal(false);
  readonly form = this.fb.group({
    usuarioId: ['', Validators.required],
    token: ['', Validators.required],
  });
  submit(): void {
    if (this.pending()) return;
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.pending.set(true);
    const v = this.form.getRawValue();
    this.auth
      .confirmEmail(v.usuarioId, v.token)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.pending.set(false)),
      )
      .subscribe({
        next: () => this.notifications.success('Correo confirmado', 'Ya puedes iniciar sesión.'),
        error: () => this.notifications.error('No se pudo confirmar', 'Revisa el ID y el token.'),
      });
  }
}
