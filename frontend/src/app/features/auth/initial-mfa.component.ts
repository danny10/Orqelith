import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { Observable, finalize, map, of, switchMap } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { RefreshService } from '../../core/auth/refresh.service';
import { problemMessage } from '../../core/api/problem-message';
import { IconComponent } from '../../shared/ui/icon.component';
import { NotificationService } from '../../shared/ui/notification.service';

@Component({
  selector: 'app-initial-mfa',
  standalone: true,
  imports: [ReactiveFormsModule, MatButtonModule, MatCardModule, IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
<main class="auth-page">
  <mat-card class="auth-card mfa-card">
    <header class="mfa-heading">
      <span class="security-icon"><app-icon name="shieldCheck"/></span>
      <h1 class="orq-form-title">Protege tu cuenta</h1>
      <p>Configuración inicial · Administrador Global</p>
    </header>
    <mat-card-content>
      <p>Para acceder a las funciones administrativas de TRAMAVIREL, debes configurar la autenticación multifactor.</p>
      @if(error()){<p class="form-error" role="alert">{{error()}}</p>}
      @if(!secret()){
        <form class="column-form" [formGroup]="passwordForm" (ngSubmit)="setup()">
          <label class="orq-field" for="mfa-password">Confirma tu contraseña</label>
          <div class="password-input">
            <input id="mfa-password" [type]="showPassword()?'text':'password'" formControlName="password" autocomplete="current-password" placeholder="Introduce tu contraseña" [readonly]="pending()" required maxlength="1024">
            <button mat-button type="button" [disabled]="pending()" [attr.aria-label]="showPassword()?'Ocultar contraseña':'Mostrar contraseña'" [attr.aria-pressed]="showPassword()" (click)="showPassword.set(!showPassword())"><app-icon [name]="showPassword()?'eyeOff':'eye'"/></button>
          </div>
          <button mat-flat-button type="submit" [disabled]="pending()||passwordForm.invalid">{{pending()?'Configurando…':'Configurar autenticador'}}</button>
        </form>
      }@else{
        <form class="column-form" [formGroup]="codeForm" (ngSubmit)="enable()">
          <p>Abre Microsoft Authenticator u otra aplicación TOTP compatible. Agrega una cuenta mediante entrada manual y utiliza esta clave. No la compartas.</p>
          <code class="mfa-secret">{{secret()}}</code>
          <label class="orq-field">Código del autenticador<input formControlName="code" type="text" inputmode="numeric" autocomplete="one-time-code" maxlength="6" required [readonly]="pending()"></label>
          <button mat-flat-button type="submit" [disabled]="pending()||codeForm.invalid">{{pending()?'Activando…':'Activar MFA'}}</button>
        </form>
      }
      <button class="logout" mat-button type="button" [disabled]="pending()" (click)="logout()">Cerrar sesión</button>
    </mat-card-content>
  </mat-card>
</main>`,
  styleUrls: ['../../shared/ui/password-input.css', './initial-mfa.component.css'],
})
export class InitialMfaComponent {
  private readonly fb = inject(FormBuilder).nonNullable;
  private readonly auth = inject(AuthService);
  private readonly refresh = inject(RefreshService);
  private readonly router = inject(Router);
  private readonly destroy = inject(DestroyRef);
  private readonly notifications = inject(NotificationService);
  readonly passwordForm = this.fb.group({
    password: ['', [Validators.required, Validators.maxLength(1024)]],
  });
  readonly codeForm = this.fb.group({
    code: ['', [Validators.required, Validators.pattern(/^[0-9]{6}$/)]],
  });
  readonly secret = signal('');
  readonly pending = signal(false);
  readonly error = signal('');
  readonly showPassword = signal(false);

  constructor() {
    this.destroy.onDestroy(() => this.clear());
  }

  private preflight(): Observable<void> {
    return this.auth.session.isNearExpiry()
      ? this.refresh.renew().pipe(map(() => void 0))
      : of(void 0);
  }

  private clear(): void {
    this.secret.set('');
    this.passwordForm.reset();
    this.codeForm.reset();
    this.showPassword.set(false);
  }

  setup(): void {
    if (this.pending() || this.passwordForm.invalid || this.secret()) return;
    this.pending.set(true);
    this.error.set('');
    const password = this.passwordForm.getRawValue().password;
    this.preflight()
      .pipe(
        switchMap(() => this.auth.setupMfa(password)),
        takeUntilDestroyed(this.destroy),
        finalize(() => {
          this.pending.set(false);
          this.passwordForm.reset();
          this.showPassword.set(false);
        }),
      )
      .subscribe({
        next: (result) => this.secret.set(result.secret),
        error: (err: unknown) => this.error.set(problemMessage(err)),
      });
  }

  enable(): void {
    if (this.pending() || !this.secret() || this.codeForm.invalid) return;
    this.pending.set(true);
    this.error.set('');
    const code = this.codeForm.getRawValue().code;
    this.preflight()
      .pipe(
        switchMap(() => this.auth.changeMfa(true, code)),
        takeUntilDestroyed(this.destroy),
        finalize(() => {
          this.pending.set(false);
          this.codeForm.reset();
        }),
      )
      .subscribe({
        next: () => {
          this.clear();
          this.notifications.success(
            'MFA habilitado',
            'Espera un nuevo código del autenticador e inicia sesión. Genera tus códigos de recuperación en Seguridad de mi cuenta.',
          );
          void this.router.navigateByUrl('/auth/login', { replaceUrl: true });
        },
        error: (err: unknown) => this.error.set(problemMessage(err)),
      });
  }

  logout(): void {
    if (this.pending()) return;
    this.pending.set(true);
    this.auth
      .logout()
      .pipe(
        takeUntilDestroyed(this.destroy),
        finalize(() => {
          this.pending.set(false);
          this.clear();
        }),
      )
      .subscribe({
        next: () => void this.router.navigateByUrl('/auth/login', { replaceUrl: true }),
        error: () => void this.router.navigateByUrl('/auth/login', { replaceUrl: true }),
      });
  }
}
