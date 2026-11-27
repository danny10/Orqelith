import { ChangeDetectionStrategy, Component, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { passwordRules } from '../../core/api/personal-data';
@Component({
  selector: 'app-password-pair',
  standalone: true,
  imports: [FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
<div class="orq-form-fields"><label>{{passwordLabel()}} {{optional()&&!confirmation()?'(opcional)':'*'}}<input [type]="visible()?'text':'password'" [ngModel]="password()||''" [ngModelOptions]="{standalone:true}" (ngModelChange)="passwordChange.emit($event||null)" maxlength="128" autocomplete="new-password" [required]="!optional()||!!confirmation()" (blur)="touched.set(true)"></label>
<label>Confirmar contraseña {{optional()&&!password()?'(opcional)':'*'}}<input [type]="visible()?'text':'password'" [ngModel]="confirmation()||''" [ngModelOptions]="{standalone:true}" (ngModelChange)="confirmationChange.emit($event||null)" maxlength="128" autocomplete="new-password" [required]="!optional()||!!password()" [attr.aria-invalid]="mismatch()" (blur)="touched.set(true)"></label></div>
<label class="orq-check"><input type="checkbox" [checked]="visible()" (change)="visible.set(!visible())"> Mostrar contraseñas</label>
@if(password()||confirmation()||((showErrors()||touched())&&!optional())){<ul class="password-rules" aria-label="Requisitos de contraseña">@for(rule of rules();track rule.label){<li [class.valid]="rule.ok">{{rule.ok?'✓':'○'}} {{rule.label}}</li>}<li [class.valid]="!!password()&&!mismatch()">{{!!password()&&!mismatch()?'✓':'○'}} Las contraseñas coinciden</li></ul>}
@if(mismatch()&&(confirmation()||showErrors()||touched())){<small class="field-error" role="alert">Las contraseñas no coinciden.</small>}`,
  styles: [
    `.password-rules{list-style:none;margin:8px 0;padding:0;font-size:12px;color:var(--muted)}.password-rules li{margin:3px 0}.password-rules .valid{color:var(--success-text)} .orq-check{margin:12px 0}`,
  ],
})
export class PasswordPairComponent {
  readonly passwordLabel = input('Contraseña inicial');
  readonly password = input<string | null>(null);
  readonly confirmation = input<string | null>(null);
  readonly optional = input(false);
  readonly showErrors = input(false);
  readonly passwordChange = output<string | null>();
  readonly confirmationChange = output<string | null>();
  readonly visible = signal(false);
  readonly touched = signal(false);
  rules() {
    return passwordRules(this.password() ?? '');
  }
  mismatch() {
    return (this.password() ?? '') !== (this.confirmation() ?? '');
  }
}
