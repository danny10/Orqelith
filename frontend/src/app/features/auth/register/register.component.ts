import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NotificationService } from '../../../shared/ui/notification.service';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { finalize } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
@Component({
  selector: 'app-register',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, MatButtonModule, MatCardModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
<main class="auth-page"><mat-card class="auth-card"><mat-card-header><mat-card-title>Crear cuenta</mat-card-title><mat-card-subtitle>Tramavirel Admin</mat-card-subtitle></mat-card-header>
<mat-card-content>@if(done()){<p role="status">Usuario registrado. Inicia sesión y completa la confirmación del correo requerida para acceder a organizaciones.</p><a routerLink="/auth/login">Ir al login</a>}@else{<form class="column-form" [formGroup]="form" (ngSubmit)="submit()">
<label class="orq-field">Nombre completo<input formControlName="nombreCompleto" autocomplete="name" required [attr.aria-invalid]="form.controls.nombreCompleto.touched && form.controls.nombreCompleto.invalid" [attr.aria-describedby]="(form.controls.nombreCompleto.touched && form.controls.nombreCompleto.invalid) ? 'orq-register-nombreCompleto-error' : null"/>@if(form.controls.nombreCompleto.touched && form.controls.nombreCompleto.invalid){<small id="orq-register-nombreCompleto-error" class="field-error" role="alert">Entre 3 y 180 caracteres</small>}</label>
<label class="orq-field">Correo electrónico<input type="email" formControlName="email" autocomplete="email" required [attr.aria-invalid]="form.controls.email.touched && form.controls.email.invalid" [attr.aria-describedby]="(form.controls.email.touched && form.controls.email.invalid) ? 'orq-register-email-error' : null"/>@if(form.controls.email.touched && form.controls.email.invalid){<small id="orq-register-email-error" class="field-error" role="alert">Correo inválido</small>}</label>
<label class="orq-field">Contraseña<input type="password" formControlName="password" autocomplete="new-password" required [attr.aria-invalid]="form.controls.password.touched && form.controls.password.invalid" [attr.aria-describedby]="(form.controls.password.touched && form.controls.password.invalid) ? 'orq-register-password-error' : null"/>@if(form.controls.password.touched && form.controls.password.invalid){<small id="orq-register-password-error" class="field-error" role="alert">Entre 8 y 128 caracteres</small>}</label>
@if(error()){<p class="form-error" role="alert">{{error()}}</p>}
<button mat-flat-button type="submit" [disabled]="pending()">{{pending()?'Registrando…':'Crear cuenta'}}</button><a routerLink="/auth/login">Ya tengo una cuenta</a>
</form>}</mat-card-content></mat-card></main>`,
})
export class RegisterComponent {
  private readonly fb = inject(FormBuilder).nonNullable;
  private readonly auth = inject(AuthService);
  private readonly destroy = inject(DestroyRef);
  private readonly notifications = inject(NotificationService);
  readonly pending = signal(false);
  readonly done = signal(false);
  readonly error = signal<string | null>(null);
  readonly form = this.fb.group({
    nombreCompleto: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(180)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(256)]],
    password: ['', [Validators.required, Validators.minLength(8), Validators.maxLength(128)]],
  });
  submit(): void {
    if (this.pending()) return;
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.pending.set(true);
    this.error.set(null);
    this.auth
      .register(this.form.getRawValue())
      .pipe(
        takeUntilDestroyed(this.destroy),
        finalize(() => this.pending.set(false)),
      )
      .subscribe({
        next: () => {
          this.done.set(true);
          this.notifications.success('Usuario registrado', 'Completa la confirmación del correo.');
        },
        error: () =>
          this.error.set(
            'No fue posible registrar la cuenta. Verifica los campos e inténtalo nuevamente.',
          ),
      });
  }
}
