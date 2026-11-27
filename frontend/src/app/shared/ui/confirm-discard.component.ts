import { ChangeDetectionStrategy, Component } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialogModule } from '@angular/material/dialog';
import { IconComponent } from './icon.component';

@Component({
  selector: 'app-confirm-discard',
  standalone: true,
  imports: [MatDialogModule, MatButtonModule, IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
<h2 mat-dialog-title><app-icon name="info"/> Cambios sin guardar</h2>
<mat-dialog-content><p>Tienes cambios pendientes de guardar. Si sales de este formulario, perderás la información ingresada.</p></mat-dialog-content>
<mat-dialog-actions align="end"><button mat-stroked-button type="button" [mat-dialog-close]="false">Continuar editando</button><button mat-flat-button type="button" [mat-dialog-close]="true">Salir sin guardar</button></mat-dialog-actions>`,
  styles: [`h2 app-icon{color:var(--brand-hover);vertical-align:middle}p{margin:0}`],
})
export class ConfirmDiscardComponent {}
