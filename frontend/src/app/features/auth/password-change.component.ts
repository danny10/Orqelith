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
<main [class.auth-page]="forced()" [class.content]="!forced()"><div class="password-layout" [class.first-access]="forced()">
@if(forced()){<div class="login-brand"><img src="tramavirel-symbol.png" alt="" width="42" height="42"><span>Tramavirel</span></div>}
<div class="page-heading"><span class="eyebrow">SEGURIDAD DE MI CUENTA</span><h1>{{forced()?'Establece tu contraseña':'Cambiar contraseña'}}</h1><p>{{forced()?'Debes reemplazar la contraseña temporal antes de acceder a tus organizaciones.':'Actualiza tu contraseña utilizando tu contraseña actual.'}}</p></div>
<form (ngSubmit)="submit()" class="password-panel"><div class="password-heading"><span class="security-icon"><app-icon name="lock"/></span><div><h2 class="orq-form-title">Seguridad de acceso</h2><p>Los campos con * son obligatorios.</p></div></div>
@if(error()){<p class="form-error" role="alert">{{error()}}</p>}
<label class="current-field">Contraseña actual *<span class="password-input"><input [type]="showCurrent()?'text':'password'" name="current" [(ngModel)]="current" autocomplete="current-password" required maxlength="1024" [disabled]="pending()"><button type="button" mat-button [attr.aria-label]="showCurrent()?'Ocultar contraseña actual':'Mostrar contraseña actual'" (click)="showCurrent.set(!showCurrent())">{{showCurrent()?'Ocultar':'Mostrar'}}</button></span></label>
<p class="recovery-note"><button mat-button type="button" disabled>¿Olvidaste tu contraseña?</button><small>Recuperación por correo temporalmente no disponible.</small></p>
<app-password-pair passwordLabel="Nueva contraseña" [password]="password" [confirmation]="confirmation" (passwordChange)="password=$event" (confirmationChange)="confirmation=$event" [showErrors]="submitted()"/>
@if(password&&current===password){<p class="field-error" role="alert">La nueva contraseña debe ser diferente de la actual.</p>}
<p class="security-note"><app-icon name="info"/> Después del cambio se cerrarán todas las sesiones. Ingresa con tu nueva contraseña y tu MFA, si lo tienes habilitado.</p>
<div class="actions">@if(forced()){<button mat-stroked-button type="button" [disabled]="pending()" (click)="logout()">Cerrar sesión</button>}@else{<a mat-stroked-button routerLink="/mi-perfil">Cancelar</a>}<button mat-flat-button type="submit" [disabled]="pending()||!valid()">{{pending()?'Actualizando…':'Actualizar contraseña'}}</button></div></form></div></main>`,
  styles: [
    `
.password-layout{width:100%;max-width:760px;margin:0 auto}.password-layout.first-access{max-width:650px}.password-panel{background:var(--surface);border:1px solid var(--border);border-radius:16px;padding:clamp(16px,3vw,30px);box-shadow:var(--panel-shadow)}.password-heading{display:flex;gap:14px;align-items:center;margin-bottom:24px;padding-bottom:18px;border-bottom:1px solid var(--border)}.password-heading h2{font-size:18px;margin:0}.password-heading p{color:var(--muted);font-size:13px;margin:4px 0 0}.security-icon{display:grid;place-items:center;width:44px;height:44px;border-radius:12px;background:var(--background);color:var(--brand);font-size:22px}.current-field{display:grid;gap:6px;color:var(--muted);font-size:13px}.password-input{display:flex;gap:6px;border:1px solid var(--border);border-radius:8px;align-items:center}.password-input:focus-within{outline:2px solid var(--brand)}.password-input input{border:0;outline:none;min-width:0;flex:1;padding:12px;background:transparent;color:var(--text);font:inherit}.recovery-note{display:flex;align-items:center;justify-content:space-between;gap:8px;flex-wrap:wrap;margin:4px 0 20px;color:var(--muted)}.security-note{display:flex;align-items:flex-start;gap:9px;background:var(--background);padding:13px;border-radius:10px;color:var(--muted);font-size:13px}.security-note app-icon{color:var(--brand)}.actions{display:flex;justify-content:flex-end;gap:12px;flex-wrap:wrap}.first-access .page-heading h1{font-size:28px}
`,
  ],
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
