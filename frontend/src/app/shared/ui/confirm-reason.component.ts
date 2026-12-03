import { createFieldIdPrefix } from './field-id';
import { IconComponent } from './icon.component';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
export interface ConfirmReasonData {
  title: string;
  description: string;
  confirmLabel: string;
  items?: readonly string[];
  facts?: readonly { label: string; value: number }[];
  danger?: boolean;
  minTrimmedLength?: number;
  initialReason?: string;
}
@Component({
  selector: 'app-confirm-reason',
  standalone: true,
  imports: [IconComponent, ReactiveFormsModule, MatDialogModule, MatButtonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<h2 mat-dialog-title><app-icon [name]="data.danger ? 'alert' : 'info'"/> {{data.title}}</h2><mat-dialog-content><p>{{data.description}}</p>@if(data.items?.length){<ul class="impact-items">@for(item of data.items;track $index){<li>{{item}}</li>}</ul>}@if(data.facts?.length){<dl class="impact-facts">@for(f of data.facts;track f.label){<div><dt>{{f.label}}</dt><dd>{{f.value}}</dd></div>}</dl><p class="impact-note">El impacto se vuelve a calcular al confirmar. La operación quedará auditada.</p>}<label class="orq-field">Motivo de la operación *<textarea [formControl]="reason" [attr.aria-invalid]="reason.invalid && reason.touched && reason.dirty" [attr.aria-describedby]="(reason.invalid && reason.touched && reason.dirty) ? fieldIdPrefix + '-error' : null" maxlength="500" rows="3" required></textarea>@if(reason.invalid&&reason.touched&&reason.dirty){<small [id]="fieldIdPrefix + '-error'" class="field-error">Indica un motivo válido.</small>}@if(data.minTrimmedLength){<small>{{data.minTrimmedLength}} a 500 caracteres</small>}</label></mat-dialog-content><mat-dialog-actions align="end"><button mat-stroked-button [mat-dialog-close]="null">Cancelar</button><button mat-flat-button [class.danger-confirm]="data.danger" [disabled]="!validReason()" (click)="confirm()">{{data.confirmLabel}}</button></mat-dialog-actions>`,
  styleUrl: './confirm-reason.component.css',
})
export class ConfirmReasonComponent {
  readonly fieldIdPrefix = createFieldIdPrefix('reason');
  readonly data = inject<ConfirmReasonData>(MAT_DIALOG_DATA);
  readonly dialog = inject(MatDialogRef<ConfirmReasonComponent, string | null>);
  readonly reason = new FormControl(this.data.initialReason ?? '', {
    nonNullable: true,
    validators: [Validators.required, Validators.maxLength(500)],
  });
  validReason(): boolean {
    return (
      this.reason.valid && this.reason.value.trim().length >= (this.data.minTrimmedLength ?? 1)
    );
  }
  confirm(): void {
    if (this.validReason()) this.dialog.close(this.reason.value.trim());
  }
}
