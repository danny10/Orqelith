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
  template: `<h2 mat-dialog-title><app-icon [name]="data.danger ? 'alert' : 'info'"/> {{data.title}}</h2><mat-dialog-content><p>{{data.description}}</p>@if(data.items?.length){<ul class="impact-items">@for(item of data.items;track $index){<li>{{item}}</li>}</ul>}@if(data.facts?.length){<dl class="impact-facts">@for(f of data.facts;track f.label){<div><dt>{{f.label}}</dt><dd>{{f.value}}</dd></div>}</dl><p class="impact-note">El impacto se vuelve a calcular al confirmar. La operación quedará auditada.</p>}<label class="orq-field">Motivo de la operación *<textarea [formControl]="reason" maxlength="500" rows="3" required></textarea>@if(reason.invalid&&reason.touched&&reason.dirty){<small class="field-error">Indica un motivo válido.</small>}@if(data.minTrimmedLength){<small>{{data.minTrimmedLength}} a 500 caracteres</small>}</label></mat-dialog-content><mat-dialog-actions align="end"><button mat-stroked-button [mat-dialog-close]="null">Cancelar</button><button mat-flat-button [class.danger-confirm]="data.danger" [disabled]="!validReason()" (click)="confirm()">{{data.confirmLabel}}</button></mat-dialog-actions>`,
  styles: [
    `.impact-items{padding-left:20px;max-height:140px;overflow:auto}.impact-facts{display:grid;gap:8px;padding:12px;background:var(--background);border-radius:8px}.impact-facts div{display:flex;justify-content:space-between;gap:12px}.impact-facts dd{margin:0;font-weight:700;color:var(--brand-hover)}.impact-note{font-size:12px;color:var(--muted)}.danger-confirm:not(:disabled){background:#b91c1c;color:white}`,
  ],
})
export class ConfirmReasonComponent {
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
