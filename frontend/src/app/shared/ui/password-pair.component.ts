import { createFieldIdPrefix } from './field-id';
import { ChangeDetectionStrategy, Component, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { passwordRules } from '../../core/api/personal-data';
@Component({
  selector: 'app-password-pair',
  standalone: true,
  imports: [FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
<div class="orq-form-fields"><label>{{passwordLabel()}} {{optional()&&!confirmation()?'(opcional)':'*'}}<input [type]="visible()?'text':'password'" [ngModel]="password()||''" [ngModelOptions]="{standalone:true}" (ngModelChange)="passwordChange.emit($event||null)" maxlength="128" autocomplete="new-password" [required]="!optional()||!!confirmation()" [attr.aria-invalid]="!!passwordErrorId() || ((showErrors() || touched()) && showRules() && hasInvalidRules())" [attr.aria-describedby]="passwordDescription()" (blur)="touched.set(true)"></label>
<label>Confirmar contraseña {{optional()&&!password()?'(opcional)':'*'}}<input [type]="visible()?'text':'password'" [ngModel]="confirmation()||''" [ngModelOptions]="{standalone:true}" (ngModelChange)="confirmationChange.emit($event||null)" maxlength="128" autocomplete="new-password" [required]="!optional()||!!password()" [attr.aria-invalid]="mismatch()" [attr.aria-describedby]="(mismatch() && (confirmation() || showErrors() || touched())) ? fieldIdPrefix + '-mismatch' : null" (blur)="touched.set(true)"></label></div>
<label class="orq-check"><input type="checkbox" [checked]="visible()" (change)="visible.set(!visible())"> Mostrar contraseñas</label>
@if(showRules()){<ul [id]="fieldIdPrefix + '-rules'" class="password-rules" aria-label="Requisitos de contraseña">@for(rule of rules();track rule.label){<li [class.valid]="rule.ok">{{rule.ok?'✓':'○'}} {{rule.label}}</li>}<li [class.valid]="!!password()&&!mismatch()">{{!!password()&&!mismatch()?'✓':'○'}} Las contraseñas coinciden</li></ul>}
@if(mismatch()&&(confirmation()||showErrors()||touched())){<small [id]="fieldIdPrefix + '-mismatch'" class="field-error" role="alert">Las contraseñas no coinciden.</small>}`,
  styleUrl: './password-pair.component.css',
})
export class PasswordPairComponent {
  readonly fieldIdPrefix = createFieldIdPrefix('password');
  readonly passwordLabel = input('Contraseña inicial');
  readonly passwordErrorId = input<string | null>(null);
  readonly password = input<string | null>(null);
  readonly confirmation = input<string | null>(null);
  readonly optional = input(false);
  readonly showErrors = input(false);
  readonly passwordChange = output<string | null>();
  readonly confirmationChange = output<string | null>();
  readonly visible = signal(false);
  readonly touched = signal(false);
  showRules(): boolean {
    return !!(
      this.password() ||
      this.confirmation() ||
      ((this.showErrors() || this.touched()) && !this.optional())
    );
  }
  hasInvalidRules(): boolean {
    return this.rules().some((rule) => !rule.ok);
  }
  passwordDescription(): string | null {
    const ids = [this.showRules() ? this.fieldIdPrefix + '-rules' : null, this.passwordErrorId()];
    return ids.filter(Boolean).join(' ') || null;
  }
  rules() {
    return passwordRules(this.password() ?? '');
  }
  mismatch() {
    return (this.password() ?? '') !== (this.confirmation() ?? '');
  }
}
