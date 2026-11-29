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
  styles: [
    `
    .conflict-notice { display: flex; align-items: center; flex-wrap: wrap; gap: 16px; padding: 20px 24px; margin: 16px 0; border: 1px solid var(--border); border-radius: 14px; background: var(--surface); color: var(--text); }
    app-icon { font-size: 22px; }
    div { flex: 1 1 220px; min-width: 0; }
    strong { font-size: 16px; }
    p { margin: 6px 0 0; font-size: 15px; line-height: 1.55; overflow-wrap: anywhere; }
    button { margin-inline-start: auto; max-width: 100%; }
  `,
  ],
})
export class ConflictNoticeComponent {
  readonly busy = input(false);
  readonly review = output<void>();
}
