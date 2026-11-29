import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';
import { IconComponent } from './icon.component';

export interface OperationResultData {
  success: boolean;
  title: string;
  description: string;
  reviewAvailable?: boolean;
  conflict?: boolean;
  cancelLabel?: string;
  reviewLabel?: string;
  reviewHint?: string;
}
@Component({
  selector: 'app-operation-result-dialog',
  standalone: true,
  imports: [MatDialogModule, MatButtonModule, IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<h2 mat-dialog-title><app-icon [name]="data.success ? 'check' : 'alert'" [class.failed]="!data.success"/> {{data.title}}</h2>
    <mat-dialog-content [class.conflict-content]="data.conflict"><p>{{data.description}}</p>@if (data.reviewAvailable) {<p>{{data.reviewHint ?? 'Tus cambios se conservan. Revisa las diferencias antes de guardar nuevamente.'}}</p>}</mat-dialog-content>
    <mat-dialog-actions align="end">@if (data.reviewAvailable) {<button mat-stroked-button [mat-dialog-close]="false">{{data.cancelLabel ?? 'Cerrar'}}</button><button mat-flat-button [mat-dialog-close]="'review'">{{data.reviewLabel ?? 'Revisar diferencias'}}</button>} @else {<button mat-flat-button [mat-dialog-close]="true">Aceptar</button>}</mat-dialog-actions>`,
  styles: [
    `h2 app-icon {color:var(--success-text);vertical-align:middle} h2 app-icon.failed {color:var(--danger)} p{margin:0;overflow-wrap:anywhere} .conflict-content{padding:24px !important;font-size:16px !important;line-height:1.6 !important} .conflict-content p+p{margin-top:16px}`,
  ],
})
export class OperationResultDialogComponent {
  readonly data = inject<OperationResultData>(MAT_DIALOG_DATA);
}
