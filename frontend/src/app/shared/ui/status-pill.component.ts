import { ChangeDetectionStrategy, Component, input } from '@angular/core';
@Component({
  selector: 'app-status-pill',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<span class="pill" [class.active]="active()"><span aria-hidden="true" class="dot"></span>{{active()?activeLabel():inactiveLabel()}}</span>`,
  styleUrl: './status-pill.component.css',
})
export class StatusPillComponent {
  readonly active = input.required<boolean>();
  readonly activeLabel = input('Activa');
  readonly inactiveLabel = input('Inactiva');
}
