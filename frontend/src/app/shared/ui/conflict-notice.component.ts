import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { IconComponent } from './icon.component';

@Component({
  selector: 'app-conflict-notice',
  standalone: true,
  imports: [MatButtonModule, IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="conflict-notice" role="status">
      <app-icon name="alert" />
      <div><strong>Hay cambios pendientes de revisión</strong><p>Tu borrador se conserva. Revisa las diferencias antes de guardar nuevamente.</p></div>
      <button mat-stroked-button type="button" [disabled]="busy()" (click)="review.emit()">{{ busy() ? 'Consultando…' : 'Revisar diferencias' }}</button>
    </section>
  `,
  styleUrl: './conflict-notice.component.css',
})
export class ConflictNoticeComponent {
  readonly busy = input(false);
  readonly review = output<void>();
}
