import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { HttpErrorResponse } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize, of, switchMap, Observable } from 'rxjs';
import { AuthTokens } from '../../core/api/contracts';
import { AuthService } from '../../core/auth/auth.service';
import { RefreshService } from '../../core/auth/refresh.service';
import { validPasswordPair } from '../../core/api/personal-data';
import { problemMessage } from '../../core/api/problem-message';
import { PasswordPairComponent } from '../../shared/ui/password-pair.component';
import { NotificationService } from '../../shared/ui/notification.service';
import { IconComponent } from '../../shared/ui/icon.component';
@Component({
  selector: 'app-password-change',
  standalone: true,
  imports: [FormsModule, RouterLink, MatButtonModule, PasswordPairComponent, IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
<div [attr.role]="forced() ? 'main' : null" [class.auth-page]="forced()" [class.content]="!forced()"><div class="password-layout" [class.first-access]="forced()">
@if(forced()){<div class="login-brand"><img src="tramavirel-symbol.png" alt="" width="42" height="42"><span>Tramavirel</span></div>}
<div class="page-heading"><span class="eyebrow">SEGURIDAD DE MI CUENTA</span><h1>{{forced()?'Establece tu contraseña':'Cambiar contraseña'}}</h1><p>{{forced()?'Debes reemplazar la contraseña temporal antes de acceder a tus organizaciones.':'Actualiza tu contraseña utilizando tu contraseña actual.'}}</p></div>
<form (ngSubmit)="submit()" class="password-panel"><div class="password-heading"><span class="security-icon"><app-icon name="lock"/></span><div><h2 class="orq-form-title">Seguridad de acceso</h2><p>Los campos con * son obligatorios.</p></div></div>
@if(error()){<p class="form-error" role="alert">{{error()}}</p>}
<label class="current-field">Contraseña actual *<span class="password-input"><input [type]="showCurrent()?'text':'password'" name="current" [attr.aria-invalid]="!!password && current === password" [attr.aria-describedby]="password && current === password ? 'orq-password-change-error' : null" [(ngModel)]="current" autocomplete="current-password" required maxlength="1024" [disabled]="pending()"><button type="button" mat-button [attr.aria-label]="showCurrent()?'Ocultar contraseña actual':'Mostrar contraseña actual'" (click)="showCurrent.set(!showCurrent())">{{showCurrent()?'Ocultar':'Mostrar'}}</button></span></label>
<p class="recovery-note"><button mat-button type="button" disabled>¿Olvidaste tu contraseña?</button><small>Recuperación por correo temporalmente no disponible.</small></p>
<app-password-pair passwordLabel="Nueva contraseña" [passwordErrorId]="password && current === password ? 'orq-password-change-error' : null" [password]="password" [confirmation]="confirmation" (passwordChange)="password=$event" (confirmationChange)="confirmation=$event" [showErrors]="submitted()"/>
@if(password&&current===password){<p id="orq-password-change-error" class="field-error" role="alert">La nueva contraseña debe ser diferente de la actual.</p>}
<p class="security-note"><app-icon name="info"/> Después del cambio se cerrarán todas las sesiones. Ingresa con tu nueva contraseña y tu MFA, si lo tienes habilitado.</p>
<div class="actions">@if(forced()){<button mat-stroked-button type="button" [disabled]="pending()" (click)="logout()">Cerrar sesión</button>}@else{<a mat-stroked-button routerLink="/mi-perfil">Cancelar</a>}<button mat-flat-button type="submit" [disabled]="pending()||!valid()">{{pending()?'Actualizando…':'Actualizar contraseña'}}</button></div></form></div></div>`,
  styleUrls: ['../../shared/ui/password-input.css', './password-change.component.css'],
})
export class PasswordChangeComponent {
  private readonly auth = inject(AuthService);
  private readonly refresh = inject(RefreshService);
  private readonly router = inject(Router);
  private readonly destroy = inject(DestroyRef);
  private readonly notification = inject(NotificationService);
  readonly forced = this.auth.session.passwordChangeRequired;
  readonly pending = signal(false);
  readonly submitted = signal(false);
  readonly error = signal('');
  readonly showCurrent = signal(false);
  current = '';
  password: string | null = null;
  confirmation: string | null = null;
  constructor() {
    this.destroy.onDestroy(() => this.clear());
  }
  valid(): boolean {
    return (
      !!this.current &&
      this.current !== this.password &&
      validPasswordPair(this.password, this.confirmation, false)
    );
  }
  private clear(): void {
    this.current = '';
    this.password = null;
    this.confirmation = null;
    this.showCurrent.set(false);
  }
  submit(): void {
    this.submitted.set(true);
    if (!this.valid() || this.pending()) return;
    this.pending.set(true);
    this.error.set('');
    const current = this.current,
      password = this.password!,
      confirmation = this.confirmation!;
    const preflight: Observable<AuthTokens | null> = this.auth.session.isNearExpiry()
      ? this.refresh.renew()
      : of(null);
    preflight
      .pipe(
        switchMap(() => this.auth.changePassword(current, password, confirmation)),
        takeUntilDestroyed(this.destroy),
        finalize(() => this.pending.set(false)),
      )
      .subscribe({
        next: () => {
          this.clear();
          this.notification.success('Contraseña actualizada. Inicia sesión nuevamente.');
          void this.router.navigateByUrl('/auth/login', { replaceUrl: true });
        },
        error: (err: unknown) => {
          this.current = '';
          if (
            err instanceof HttpErrorResponse &&
            err.status === 401 &&
            !this.auth.session.loggedIn()
          ) {
            this.clear();
            void this.router.navigateByUrl('/auth/login', { replaceUrl: true });
            return;
          }
          this.error.set(problemMessage(err));
        },
      });
  }
  logout(): void {
    if (this.pending()) return;
    this.pending.set(true);
    this.auth
      .logout()
      .pipe(
        takeUntilDestroyed(this.destroy),
        finalize(() => this.pending.set(false)),
      )
      .subscribe({
        next: () => void this.router.navigateByUrl('/auth/login', { replaceUrl: true }),
        error: () => void this.router.navigateByUrl('/auth/login', { replaceUrl: true }),
      });
  }
}
