import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { finalize } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
@Component({selector:'app-register',standalone:true,imports:[ReactiveFormsModule,RouterLink,MatButtonModule,MatCardModule,MatFormFieldModule,MatInputModule],changeDetection:ChangeDetectionStrategy.OnPush,template:`
<main class="auth-page"><mat-card class="auth-card"><mat-card-header><mat-card-title>Crear cuenta</mat-card-title><mat-card-subtitle>Orqelith Admin</mat-card-subtitle></mat-card-header>
<mat-card-content>@if(done()){<p role="status">Usuario registrado. Inicia sesión y completa la confirmación del correo requerida para acceder a organizaciones.</p><a routerLink="/auth/login">Ir al login</a>}@else{<form class="column-form" [formGroup]="form" (ngSubmit)="submit()">
<mat-form-field appearance="outline"><mat-label>Nombre completo</mat-label><input matInput formControlName="nombreCompleto" autocomplete="name" required/>@if(form.controls.nombreCompleto.touched && form.controls.nombreCompleto.invalid){<mat-error>Entre 3 y 180 caracteres</mat-error>}</mat-form-field>
<mat-form-field appearance="outline"><mat-label>Correo electrónico</mat-label><input matInput type="email" formControlName="email" autocomplete="email" required/>@if(form.controls.email.touched && form.controls.email.invalid){<mat-error>Correo inválido</mat-error>}</mat-form-field>
<mat-form-field appearance="outline"><mat-label>Contraseña</mat-label><input matInput type="password" formControlName="password" autocomplete="new-password" required/>@if(form.controls.password.touched && form.controls.password.invalid){<mat-error>Entre 8 y 128 caracteres</mat-error>}</mat-form-field>
@if(error()){<p class="form-error" role="alert">{{error()}}</p>}
<button mat-flat-button type="submit" [disabled]="pending()">{{pending()?'Registrando…':'Crear cuenta'}}</button><a routerLink="/auth/login">Ya tengo una cuenta</a>
</form>}</mat-card-content></mat-card></main>`})
export class RegisterComponent {
 private readonly fb=inject(FormBuilder).nonNullable;
 private readonly auth=inject(AuthService);
 readonly pending=signal(false); readonly done=signal(false); readonly error=signal<string|null>(null);
 readonly form=this.fb.group({nombreCompleto:['',[Validators.required,Validators.minLength(3),Validators.maxLength(180)]],email:['',[Validators.required,Validators.email,Validators.maxLength(256)]],password:['',[Validators.required,Validators.minLength(8),Validators.maxLength(128)]]});
 submit():void{if(this.pending())return;if(this.form.invalid){this.form.markAllAsTouched();return;}this.pending.set(true);this.error.set(null);
 this.auth.register(this.form.getRawValue()).pipe(finalize(()=>this.pending.set(false))).subscribe({next:()=>this.done.set(true),error:()=>this.error.set('No fue posible registrar la cuenta. Verifica los campos e inténtalo nuevamente.')});}
}
