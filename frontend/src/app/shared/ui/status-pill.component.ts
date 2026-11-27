import { ChangeDetectionStrategy, Component, input } from '@angular/core';
@Component({
  selector: 'app-status-pill',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<span class="pill" [class.active]="active()"><span aria-hidden="true" class="dot"></span>{{active()?activeLabel():inactiveLabel()}}</span>`,
  styles: [
    `.pill{display:inline-flex;gap:6px;align-items:center;padding:4px 10px;border-radius:999px;font-size:12px;font-weight:650;background:var(--background);color:var(--muted);white-space:nowrap}.pill.active{background:var(--success-bg);color:var(--success-text)}.dot{width:7px;height:7px;border-radius:50%;background:currentColor}`,
  ],
})
export class StatusPillComponent {
  readonly active = input.required<boolean>();
  readonly activeLabel = input('Activa');
  readonly inactiveLabel = input('Inactiva');
}
