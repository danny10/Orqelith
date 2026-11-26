import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { finalize } from 'rxjs';
import { HttpErrorResponse } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AuthService } from '../../../core/auth/auth.service';
import { problemMessage } from '../../../core/api/problem-message';
@Component({selector:'app-login',standalone:true,imports:[ReactiveFormsModule,RouterLink,MatButtonModule,MatCardModule,MatFormFieldModule,MatInputModule],changeDetection:ChangeDetectionStrategy.OnPush,template:`
<main class="auth-page"><mat-card class="auth-card"><div class="login-brand"><img src="orqelith.svg" alt="" width="48" height="48"><span>Orqelith</span></div><mat-card-header><mat-card-title>Bienvenido a Orqelith</mat-card-title><mat-card-subtitle>Ingresa con tu cuenta</mat-card-subtitle></mat-card-header>
<mat-card-content><form [formGroup]="form" (ngSubmit)="submit()" class="column-form">
<mat-form-field appearance="outline"><mat-label>Correo electrónico</mat-label><input matInput type="email" autocomplete="username" formControlName="email" [readonly]="mfaRequired()" required/>@if(form.controls.email.touched && form.controls.email.invalid){<mat-error>Introduce un correo válido</mat-error>}</mat-form-field>
<mat-form-field appearance="outline"><mat-label>Contraseña</mat-label><input matInput type="password" autocomplete="current-password" formControlName="password" [readonly]="mfaRequired()" required/>@if(form.controls.password.touched && form.controls.password.invalid){<mat-error>La contraseña es obligatoria</mat-error>}</mat-form-field>
@if(mfaRequired()){
<p>Introduce el código actual de tu aplicación autenticadora.</p>
<mat-form-field appearance="outline"><mat-label>Código MFA</mat-label><input matInput type="text" inputmode="numeric" autocomplete="one-time-code" maxlength="6" formControlName="codigoMfa" required/></mat-form-field>
<button mat-button type="button" (click)="cancelMfa()" [disabled]="pending()">Volver a credenciales</button>
}
@if(error()){<p class="form-error" role="alert">{{error()}}</p>}
<button mat-flat-button type="submit" [disabled]="pending()">{{pending()?'Ingresando…':mfaRequired()?'Verificar código':'Iniciar sesión'}}</button>
<a routerLink="/auth/confirmar-correo">Confirmar correo</a><span class="disabled-link" aria-disabled="true">¿Olvidaste tu contraseña? · No disponible</span>
</form></mat-card-content></mat-card></main>`})
export class LoginComponent {
 private readonly fb=inject(FormBuilder).nonNullable;
 private readonly auth=inject(AuthService);
 private readonly router=inject(Router);
 private readonly destroy=inject(DestroyRef);
 readonly mfaRequired=signal(false);
 readonly pending=signal(false);
 readonly error=signal<string|null>(null);
 readonly form=this.fb.group({email:['',[Validators.required,Validators.email]],password:['',Validators.required],codigoMfa:['']});
 cancelMfa():void {
  this.mfaRequired.set(false);
  this.form.controls.codigoMfa.clearValidators();
  this.form.controls.codigoMfa.reset('');
  this.form.controls.codigoMfa.updateValueAndValidity();
  this.form.controls.password.reset('');
  this.error.set(null);
 }
 submit():void{
  if(this.pending())return;
  if(this.form.invalid){this.form.markAllAsTouched();return;}
  this.pending.set(true);this.error.set(null);
  const value=this.form.getRawValue();
  this.auth.login({email:value.email,password:value.password,codigoMfa:this.mfaRequired()?value.codigoMfa.trim():null}).pipe(takeUntilDestroyed(this.destroy),finalize(()=>this.pending.set(false))).subscribe({next:()=>{
    this.form.reset();
    void this.router.navigateByUrl(this.auth.session.passwordChangeRequired()?'/auth/cambiar-contrasena-inicial':this.auth.session.organizationId() && !this.auth.session.roles().includes('AdministradorGlobal') ? '/dashboard' : '/organizaciones');
  },error:(err:unknown)=>{
    const message=this.loginError(err);
    if(err instanceof HttpErrorResponse && err.status===401 && (err.error?.code==='MFA_REQUIRED'||message==='Código MFA requerido.')) {
      this.mfaRequired.set(true);
      this.form.controls.codigoMfa.setValidators([Validators.required,Validators.pattern(/^\d{6}$/)]);
      this.form.controls.codigoMfa.updateValueAndValidity();
      this.error.set(null);
    }else{
      if(this.mfaRequired())this.form.controls.codigoMfa.reset('');
      this.error.set(message);
    }
  }});
 }
 private loginError(err: unknown): string { return problemMessage(err, 'No fue posible iniciar sesión. Intenta más tarde.'); }
}
