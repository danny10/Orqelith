import { createFieldIdPrefix } from '../../shared/ui/field-id';
import { ChangeDetectionStrategy, Component, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ProvisionDraft } from '../../core/api/organization-management.contracts';
import { newPersonal } from '../../core/api/personal-data';
import { PersonalFieldsComponent } from '../../shared/ui/personal-fields.component';
import { PasswordPairComponent } from '../../shared/ui/password-pair.component';
export { newProvision, validProvision } from './provision-draft';
@Component({
  selector: 'app-provision-fields',
  standalone: true,
  imports: [FormsModule, PersonalFieldsComponent, PasswordPairComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
@if(allowExisting()){<fieldset><legend>Tipo de cuenta</legend><label class="orq-check"><input type="radio" [checked]="!model().vincularExistente" (change)="selectMode(false)"> Crear nuevo usuario</label><label class="orq-check"><input type="radio" [checked]="model().vincularExistente" (change)="selectMode(true)"> Vincular cuenta existente</label></fieldset>}
@if(!model().vincularExistente){<app-personal-fields [model]="model().datosPersonales" [showErrors]="showErrors()" (changed)="changed.emit()"/>}
<h4>Datos de acceso</h4><div class="orq-form-fields"><label>Correo electrónico *<input type="email" [(ngModel)]="model().email" [ngModelOptions]="{standalone:true}" required maxlength="256" autocomplete="off" (ngModelChange)="changed.emit()" (blur)="emailTouched.set(true)" [attr.aria-invalid]="(emailTouched() || showErrors()) && !emailValid()" [attr.aria-describedby]="((emailTouched() || showErrors()) && !emailValid()) ? fieldIdPrefix + '-email' : null">@if((emailTouched()||showErrors())&&!emailValid()){<small [id]="fieldIdPrefix + '-email'" class="field-error">Ingresa un correo válido.</small>}</label></div>
@if(!model().vincularExistente){<fieldset class="activation-modes"><legend>Modalidad de activación</legend><label class="orq-check"><input type="radio" checked disabled> Activación administrativa</label><p>La cuenta queda habilitada sin verificar el correo.</p><label class="orq-check"><input type="radio" disabled> Activación por correo electrónico (no disponible)</label></fieldset><app-password-pair [password]="model().password" [confirmation]="model().confirmarPassword" [optional]="false" [showErrors]="showErrors()" (passwordChange)="setPassword($event,false)" (confirmationChange)="setPassword($event,true)"/><p class="activation-note">El usuario deberá cambiar su contraseña inicial en el primer acceso. La verificación de correo permanece pendiente. MFA es recomendado.</p>}
@else{<p>Se conservan los datos y la seguridad de la cuenta existente.</p>}
<small>Los campos marcados con * son obligatorios.</small>`,
  styleUrl: './provision-fields.component.css',
})
export class ProvisionFieldsComponent {
  readonly fieldIdPrefix = createFieldIdPrefix('provision');
  readonly model = input.required<ProvisionDraft>();
  readonly allowExisting = input(true);
  readonly showErrors = input(false);
  readonly changed = output<void>();
  readonly emailTouched = signal(false);
  emailValid() {
    return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(this.model().email.trim());
  }
  setPassword(value: string | null, confirmation: boolean) {
    if (confirmation) this.model().confirmarPassword = value;
    else this.model().password = value;
    this.changed.emit();
  }
  selectMode(existing: boolean) {
    const m = this.model();
    if ((existing && !this.allowExisting()) || m.vincularExistente === existing) return;
    m.vincularExistente = existing;
    m.nombreCompleto = null;
    m.password = null;
    m.confirmarPassword = null;
    m.datosPersonales = newPersonal();
    m.enviarInvitacion = false;
    this.changed.emit();
  }
}
