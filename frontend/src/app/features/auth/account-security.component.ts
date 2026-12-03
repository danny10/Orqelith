import { Roles } from '../../core/auth/roles';
import { NotificationService } from '../../shared/ui/notification.service';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { finalize } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { ProfileService } from '../profile/profile.service';
import { problemMessage } from '../../core/api/problem-message';
@Component({
  selector: 'app-account-security',
  standalone: true,
  imports: [FormsModule, RouterLink, MatButtonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
<section class="content"><div class="page-heading"><span class="eyebrow">MI CUENTA</span><h1>Seguridad de mi cuenta</h1><p>Configura la verificación de correo y el segundo factor.</p></div>
@if(error()){<p role="alert" class="form-error">{{error()}}</p>}
<div class="panel"><h2>Correo electrónico</h2><p>{{auth.session.email()}}</p>@if(confirmed()===true){<p>Correo confirmado.</p>}@else if(confirmed()===false){<button mat-flat-button disabled>Solicitar correo de verificación</button><p>Envío de correo temporalmente no disponible.</p><a mat-button routerLink="/auth/confirmar-correo">Confirmar correo</a>}@else{<p>Consultando estado…</p>}</div>
<div class="panel"><h2 class="orq-form-title">Autenticación multifactor</h2>@if(mfa()===true){<p>MFA habilitado. El código se solicita al iniciar una nueva sesión.</p>
<h3>Códigos de recuperación</h3>
<p>Genera diez códigos de un solo uso. Guarda los códigos en un lugar privado y seguro. Generar otros invalida los anteriores. Usa un código del autenticador que no hayas utilizado antes.</p>
@if(recoveryCodes().length){<div role="status"><p>Estos códigos se muestran una sola vez. No los compartas.</p><ul>@for(item of recoveryCodes(); track item){<li><code>{{item}}</code></li>}</ul><button mat-button type="button" (click)="recoveryCodes.set([])">Ocultar códigos</button></div>}
<form (ngSubmit)="generateRecoveryCodes()"><label class="orq-field">Contraseña<input name="recoveryPassword" type="password" [(ngModel)]="recoveryPassword" autocomplete="current-password" required></label>
<label class="orq-field">Código del autenticador<input name="recoveryCode" [(ngModel)]="recoveryCode" inputmode="numeric" autocomplete="one-time-code" maxlength="6" required></label>
<button mat-stroked-button type="submit" [disabled]="pending()||!recoveryPassword||recoveryCode.length!==6">Generar códigos de recuperación</button></form>
@if(global()===false){<form (ngSubmit)="disable()"><p>Para desactivar MFA, confirma tu contraseña y un código actual. Se cerrarán todas tus sesiones.</p>
<label class="orq-field">Contraseña<input name="disablePassword" type="password" [(ngModel)]="password" autocomplete="current-password" required></label>
<label class="orq-field">Código del autenticador<input name="disableCode" [(ngModel)]="code" inputmode="numeric" autocomplete="one-time-code" maxlength="6" required></label>
<button mat-stroked-button type="submit" [disabled]="pending()||!password||code.length!==6">Desactivar MFA</button></form>}
@else if(global()===true){<p>El Administrador Global debe mantener MFA habilitado.</p>}}@else if(mfa()===false){<p>{{global()===true ? "MFA es obligatorio para administrar como Global." : "MFA es opcional y recomendado para proteger tu cuenta."}}</p>@if(!secret()){<form (ngSubmit)="setup()"><label class="orq-field">Confirma tu contraseña<input name="password" type="password" [(ngModel)]="password" autocomplete="current-password" required></label><button mat-flat-button [disabled]="pending()||!password">Configurar autenticador</button></form>}@else{<p>Agrega una cuenta TOTP en tu aplicación de autenticación utilizando esta clave. No la compartas.</p><code>{{secret()}}</code><form (ngSubmit)="enable()"><label class="orq-field">Código del autenticador<input name="code" [(ngModel)]="code" inputmode="numeric" autocomplete="one-time-code" maxlength="6" required></label><button mat-flat-button [disabled]="pending()||code.length!==6">Activar MFA</button></form>}}@else{<p>Consultando estado…</p>}</div>
</section>`,
  styleUrl: './account-security.component.css',
})
export class AccountSecurityComponent {
  readonly auth = inject(AuthService);
  private readonly notifications = inject(NotificationService);
  private readonly profile = inject(ProfileService);
  private readonly router = inject(Router);
  private readonly destroy = inject(DestroyRef);
  readonly global = signal<boolean | null>(null);
  readonly confirmed = signal<boolean | null>(null);
  readonly mfa = signal<boolean | null>(null);
  readonly secret = signal('');
  readonly recoveryCodes = signal<string[]>([]);
  recoveryPassword = '';
  recoveryCode = '';
  readonly pending = signal(false);
  readonly error = signal('');
  password = '';
  code = '';
  constructor() {
    this.profile
      .getMe()
      .pipe(takeUntilDestroyed(this.destroy))
      .subscribe({
        next: (u) => {
          this.global.set(u.roles.includes(Roles.globalAdmin));
          this.confirmed.set(u.emailConfirmado ?? null);
          this.mfa.set(u.mfaHabilitado ?? null);
        },
        error: (err) => this.error.set(problemMessage(err)),
      });
    this.destroy.onDestroy(() => {
      this.secret.set('');
      this.recoveryCodes.set([]);
      this.recoveryPassword = '';
      this.recoveryCode = '';
      this.password = '';
      this.code = '';
    });
  }
  confirmMail(): void {
    if (this.pending()) return;
    this.pending.set(true);
    this.auth
      .sendEmailConfirmation()
      .pipe(
        takeUntilDestroyed(this.destroy),
        finalize(() => this.pending.set(false)),
      )
      .subscribe({
        next: () => this.notifications.success('Correo solicitado', 'Revisa tu correo.'),
        error: (err) => this.error.set(problemMessage(err)),
      });
  }
  setup(): void {
    if (this.pending() || !this.password) return;
    this.pending.set(true);
    this.error.set('');
    this.auth
      .setupMfa(this.password)
      .pipe(
        takeUntilDestroyed(this.destroy),
        finalize(() => {
          this.pending.set(false);
          this.password = '';
        }),
      )
      .subscribe({
        next: (r) => this.secret.set(r.secret),
        error: (err) => this.error.set(problemMessage(err)),
      });
  }
  enable(): void {
    if (this.pending() || !this.secret() || !/^\d{6}$/.test(this.code)) return;
    this.pending.set(true);
    this.error.set('');
    this.auth
      .changeMfa(true, this.code)
      .pipe(
        takeUntilDestroyed(this.destroy),
        finalize(() => this.pending.set(false)),
      )
      .subscribe({
        next: () => {
          this.secret.set('');
          this.code = '';
          this.notifications.success(
            'MFA habilitado',
            'Espera un nuevo código del autenticador e inicia sesión. Genera tus códigos de recuperación en Seguridad de mi cuenta.',
          );
          void this.router.navigateByUrl('/auth/login');
        },
        error: (err) => this.error.set(problemMessage(err)),
      });
  }
  generateRecoveryCodes(): void {
    if (
      this.pending() ||
      this.mfa() !== true ||
      !this.recoveryPassword ||
      !/^\d{6}$/.test(this.recoveryCode)
    )
      return;
    this.pending.set(true);
    this.error.set('');
    this.recoveryCodes.set([]);
    this.auth
      .generateMfaRecoveryCodes(this.recoveryPassword, this.recoveryCode)
      .pipe(
        takeUntilDestroyed(this.destroy),
        finalize(() => {
          this.pending.set(false);
          this.recoveryPassword = '';
          this.recoveryCode = '';
        }),
      )
      .subscribe({
        next: (response) => this.recoveryCodes.set(response.codigos),
        error: (err) => this.error.set(problemMessage(err)),
      });
  }
  disable(): void {
    if (this.pending() || this.global() !== false || !this.password || !/^\d{6}$/.test(this.code))
      return;
    this.pending.set(true);
    this.error.set('');
    this.auth
      .changeMfa(false, this.code, this.password)
      .pipe(
        takeUntilDestroyed(this.destroy),
        finalize(() => {
          this.pending.set(false);
          this.password = '';
          this.code = '';
        }),
      )
      .subscribe({
        next: () => {
          this.notifications.success('MFA deshabilitado', 'Inicia sesión nuevamente.');
          void this.router.navigateByUrl('/auth/login');
        },
        error: (err) => this.error.set(problemMessage(err)),
      });
  }
}
