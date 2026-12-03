import { IconComponent } from '../../shared/ui/icon.component';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { DatePipe } from '@angular/common';
import { MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';
import { MatButtonModule } from '@angular/material/button';
import { AuditEntry } from '../../core/api/organization-management.contracts';
import {
  auditActionLabel,
  auditChanges,
  auditLabel,
  auditValue,
  safeAuditValue,
} from './audit-presentation';
@Component({
  selector: 'app-audit-detail-dialog',
  standalone: true,
  imports: [IconComponent, DatePipe, MatDialogModule, MatButtonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
<h2 mat-dialog-title><app-icon name="history"/> Detalle del cambio</h2><mat-dialog-content><dl><dt>Acción</dt><dd>{{action(entry)}}</dd><dt>Fecha</dt><dd>{{entry.creadaUtc | date:'medium'}}</dd><dt>Responsable</dt><dd>{{entry.actorNombre || (entry.actorId ? 'Nombre no disponible' : 'Sistema')}}</dd><dt>Organización</dt><dd>{{entry.organizacionNombre || (entry.organizacionId ? 'Organización no disponible' : 'Global')}}</dd><dt>Entidad</dt><dd>{{label(entry.entidad || 'Evento anterior')}} · {{entry.entidadNombre || 'Nombre no disponible'}}</dd>@if(entry.motivo){<dt>Motivo</dt><dd>{{safe(entry.motivo)}}</dd>}</dl>
<div class="table-wrap" tabindex="0" role="region" aria-label="Detalle de campos modificados"><table class="orq-data-table" aria-label="Campos modificados"><thead><tr><th scope="col">Campo</th><th scope="col">Anterior</th><th scope="col">Nuevo</th></tr></thead><tbody>@for(c of changes;track c.key){<tr><td>{{label(c.key)}}</td><td>{{value(c.key,c.before)}}</td><td>{{value(c.key,c.after)}}</td></tr>}@empty{<tr><td colspan="3">Sin detalle adicional disponible.</td></tr>}</tbody></table></div></mat-dialog-content><mat-dialog-actions align="end"><button mat-flat-button mat-dialog-close>Cerrar</button></mat-dialog-actions>`,
  styleUrl: './audit-detail-dialog.component.css',
})
export class AuditDetailDialogComponent {
  readonly entry = inject<AuditEntry>(MAT_DIALOG_DATA);
  readonly changes = auditChanges(this.entry);
  readonly label = auditLabel;
  readonly action = auditActionLabel;
  readonly value = auditValue;
  readonly safe = safeAuditValue;
}
