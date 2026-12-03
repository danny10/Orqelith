import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { finalize } from 'rxjs';
import { HttpErrorResponse } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AuthService } from '../../../core/auth/auth.service';
import { postLoginPath } from '../../../core/auth/access-navigation';
import { problemMessage } from '../../../core/api/problem-message';
@Component({
  selector: 'app-login',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, MatButtonModule, MatCardModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
<main class="auth-page"><mat-card class="auth-card"><div class="login-brand"><img src="tramavirel-symbol.png" alt="" width="48" height="48"><span>Tramavirel</span></div><mat-card-header><mat-card-title>Bienvenido a Tramavirel</mat-card-title><mat-card-subtitle>Ingresa con tu cuenta</mat-card-subtitle></mat-card-header>
<mat-card-content><form [formGroup]="form" (ngSubmit)="submit()" class="column-form">
<label class="orq-field">Correo electrónico<input type="email" autocomplete="username" formControlName="email" [readonly]="mfaRequired()" required [attr.aria-invalid]="form.controls.email.touched && form.controls.email.invalid" [attr.aria-describedby]="(form.controls.email.touched && form.controls.email.invalid) ? 'orq-login-email-error' : null"/>@if(form.controls.email.touched && form.controls.email.invalid){<small id="orq-login-email-error" class="field-error" role="alert">Introduce un correo válido</small>}</label>
<label class="orq-field">Contraseña<input type="password" autocomplete="current-password" formControlName="password" [readonly]="mfaRequired()" required [attr.aria-invalid]="form.controls.password.touched && form.controls.password.invalid" [attr.aria-describedby]="(form.controls.password.touched && form.controls.password.invalid) ? 'orq-login-password-error' : null"/>@if(form.controls.password.touched && form.controls.password.invalid){<small id="orq-login-password-error" class="field-error" role="alert">La contraseña es obligatoria</small>}</label>
@if(mfaRequired()){
<p>Introduce un código nuevo de tu aplicación autenticadora o un código de recuperación.</p>
<label class="orq-field">Código MFA o de recuperación<input type="text" autocomplete="one-time-code" maxlength="32" formControlName="codigoMfa" required/></label>
<button mat-button type="button" (click)="cancelMfa()" [disabled]="pending()">Volver a credenciales</button>
}
@if(error()){<p class="form-error" role="alert">{{error()}}</p>}
<button mat-flat-button type="submit" [disabled]="pending()">{{pending()?'Ingresando…':mfaRequired()?'Verificar código':'Iniciar sesión'}}</button>
<a routerLink="/auth/confirmar-correo">Confirmar correo</a><span class="disabled-link" aria-disabled="true">¿Olvidaste tu contraseña? · No disponible</span>
</form></mat-card-content></mat-card></main>`,
})
export class LoginComponent {
  private readonly fb = inject(FormBuilder).nonNullable;
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly destroy = inject(DestroyRef);
  readonly mfaRequired = signal(false);
  readonly pending = signal(false);
  readonly error = signal<string | null>(null);
  readonly form = this.fb.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required],
    codigoMfa: [''],
  });
  cancelMfa(): void {
    this.mfaRequired.set(false);
    this.form.controls.codigoMfa.clearValidators();
    this.form.controls.codigoMfa.reset('');
    this.form.controls.codigoMfa.updateValueAndValidity();
    this.form.controls.password.reset('');
    this.error.set(null);
  }
  submit(): void {
    if (this.pending()) return;
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.pending.set(true);
    this.error.set(null);
    const value = this.form.getRawValue();
    this.auth
      .login({
        email: value.email,
        password: value.password,
        codigoMfa: this.mfaRequired() ? value.codigoMfa.trim() : null,
      })
      .pipe(
        takeUntilDestroyed(this.destroy),
        finalize(() => this.pending.set(false)),
      )
      .subscribe({
        next: () => {
          this.form.reset();
          void this.router.navigateByUrl(postLoginPath(this.auth.session));
        },
        error: (err: unknown) => {
          const message = this.loginError(err);
          if (
            err instanceof HttpErrorResponse &&
            err.status === 401 &&
            (err.error?.code === 'MFA_REQUIRED' || message === 'Código MFA requerido.')
          ) {
            this.mfaRequired.set(true);
            this.form.controls.codigoMfa.setValidators([
              Validators.required,
              Validators.pattern(/^(?:\d{6}|[0-9a-fA-F]{32})$/),
            ]);
            this.form.controls.codigoMfa.updateValueAndValidity();
            this.error.set(null);
          } else {
            if (this.mfaRequired()) this.form.controls.codigoMfa.reset('');
            this.error.set(message);
          }
        },
      });
  }
  private loginError(err: unknown): string {
    return problemMessage(err, 'No fue posible iniciar sesión. Intenta más tarde.');
  }
}
