import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';
import { IconComponent } from './icon.component';

export interface OperationResultData {
  success: boolean;
  title: string;
  description: string;
}
@Component({
  selector: 'app-operation-result-dialog',
  standalone: true,
  imports: [MatDialogModule, MatButtonModule, IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<h2 mat-dialog-title><app-icon [name]="data.success ? 'check' : 'alert'" [class.failed]="!data.success"/> {{data.title}}</h2>
    <mat-dialog-content><p>{{data.description}}</p></mat-dialog-content>
    <mat-dialog-actions align="end"><button mat-flat-button [mat-dialog-close]="true">Aceptar</button></mat-dialog-actions>`,
  styles: [
    `h2 app-icon {color:var(--success-text);vertical-align:middle} h2 app-icon.failed {color:var(--danger)} p{margin:0;overflow-wrap:anywhere}`,
  ],
})
export class OperationResultDialogComponent {
  readonly data = inject<OperationResultData>(MAT_DIALOG_DATA);
}
